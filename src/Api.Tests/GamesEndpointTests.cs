using GameCollection.Testing.Postgres;
using Npgsql;
using Shouldly;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Api.Tests;

public sealed class GamesEndpointTests
{
	private readonly PostgresContainerFixture _postgres;

	public GamesEndpointTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
	}

	[Fact]
	[Trait("AC", "111UC1")]
	public async Task PostFromBgg_ClientSendsSkipFlagAndCollId_IgnoresThemAnswersCreatedWithPendingAndTheListShowsIt()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();

		var created = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Azul", bggId = 230802, bggCollId = 5, skipBggWrite = true }, TestContext.Current.CancellationToken);

		created.StatusCode.ShouldBe(HttpStatusCode.Created);
		using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
		body.RootElement.GetProperty("bggStatus").GetString().ShouldBe("pending");
		var id = body.RootElement.GetProperty("id").GetGuid();

		using var list = JsonDocument.Parse(await client.GetStringAsync("/api/games", TestContext.Current.CancellationToken));
		var game = list.RootElement.EnumerateArray().Single(g => g.GetProperty("id").GetGuid() == id);
		game.GetProperty("bggStatus").GetString().ShouldBe("pending");
	}

	[Theory]
	[Trait("AC", "190UC6")]
	[InlineData(0)]
	[InlineData(-3)]
	public async Task PostFromBgg_CommunityAgeBelowOne_AnswersBadRequestAndSavesNothing(int communityAge)
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();

		var refused = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Azul", bggId = 230802, bggCommunityAge = communityAge }, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		using var list = JsonDocument.Parse(await client.GetStringAsync("/api/games", TestContext.Current.CancellationToken));
		list.RootElement.GetArrayLength().ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "111UC2")]
	public async Task Delete_BggGame_AnswersNoContentAndAnUnknownGameAnswersNotFound()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var created = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Azul", bggId = 230802 }, TestContext.Current.CancellationToken);
		using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
		var id = body.RootElement.GetProperty("id").GetGuid();

		var deleted = await client.DeleteAsync($"/api/games/{id}", TestContext.Current.CancellationToken);
		var deletedAgain = await client.DeleteAsync($"/api/games/{id}", TestContext.Current.CancellationToken);

		deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		deletedAgain.StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("AC", "112UC1")]
	public async Task PostFromBgg_RemoveOfTheBggGameNotFinished_AnswersConflictWithTheReasonCodeAndSavesNothing()
	{
		var database = await _postgres.CreateDatabaseAsync();
		var jobsDatabase = await _postgres.CreateDatabaseAsync();
		await using var factory = new ApiFactory(database, jobsDatabase);
		using var client = factory.CreateClient();
		await using (var connection = new NpgsqlConnection(jobsDatabase))
		{
			await connection.OpenAsync(TestContext.Current.CancellationToken);
			await using var insert = new NpgsqlCommand(
				"""
				insert into bgg_write_requests (id, kind, bgg_id, game_id, name, account, idempotency_key, status, attempts, created_at, updated_at)
				values (gen_random_uuid(), 'remove', 230802, gen_random_uuid(), '', 'owner', 'remove:held', 'queued', 0, now(), now())
				""",
				connection);
			await insert.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
		}

		var refused = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Azul", bggId = 230802 }, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"bgg-remove-not-finished"}""");
		using var list = JsonDocument.Parse(await client.GetStringAsync("/api/games", TestContext.Current.CancellationToken));
		list.RootElement.GetArrayLength().ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "142UC12")]
	public async Task Put_BggGame_AnswersConflictWithTheReasonCodeAndKeepsTheValues()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var created = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Catan", bggId = 13, playTimeMinutes = 90 }, TestContext.Current.CancellationToken);
		using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
		var id = body.RootElement.GetProperty("id").GetGuid();

		var refused = await client.PutAsJsonAsync($"/api/games/{id}", new { name = "Catan Edited", playTimeMinutes = 15 }, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"bgg-game-read-only"}""");
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("name").GetString().ShouldBe("Catan");
		game.RootElement.GetProperty("playTimeMinutes").GetInt32().ShouldBe(90);
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task PutRating_BggGame_AnswersNoContentAndTheGameShowsTheRatingAsPending()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8.5 }, TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerRating").GetDecimal().ShouldBe(8.5m);
		game.RootElement.GetProperty("ownerRatingStatus").GetString().ShouldBe("pending");
	}

	[Theory]
	[Trait("AC", "192UC2")]
	[InlineData("7.3")]
	[InlineData("0")]
	[InlineData("11")]
	[InlineData("null")]
	public async Task PutRating_RatingNotAllowed_AnswersConflictWithTheReasonCodeAndKeepsTheGame(string rating)
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		using var content = new StringContent($"{{\"rating\":{rating}}}", System.Text.Encoding.UTF8, "application/json");

		var refused = await client.PutAsync($"/api/games/{id}/owner-values/rating", content, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"rating-not-allowed"}""");
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerRatingStatus").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "192UC4")]
	public async Task PutAndDeleteRating_GameAddedByHand_AnswerConflictWithTheReasonCode()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var created = await client.PostAsJsonAsync("/api/games", new { name = "Homebrew" }, TestContext.Current.CancellationToken);
		var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.GetGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/rating", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await saved.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"rating-needs-bgg-game"}""");
		cleared.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await cleared.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"rating-needs-bgg-game"}""");
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public async Task DeleteRating_GameWithARating_AnswersNoContentAndTheGameShowsNoRatingAsPending()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);

		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/rating", TestContext.Current.CancellationToken);

		cleared.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerRating").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerRatingStatus").GetString().ShouldBe("pending");
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task PutAndDeleteRating_UnknownGame_AnswerNotFound()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = Guid.NewGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/rating", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		cleared.StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task PostRetry_UnknownGameAnswersNotFoundAndAGameWithNoUnsentRatingAnswersConflict()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);

		var unknown = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/rating/retry", null, TestContext.Current.CancellationToken);
		var nothing = await client.PostAsync($"/api/games/{id}/owner-values/rating/retry", null, TestContext.Current.CancellationToken);

		unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		nothing.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothing.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public async Task PostCancel_UnknownGameAnswersNotFoundAndAGameWithNoUnsentRatingAnswersConflict()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);

		var unknown = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/rating/cancel", null, TestContext.Current.CancellationToken);
		var nothing = await client.PostAsync($"/api/games/{id}/owner-values/rating/cancel", null, TestContext.Current.CancellationToken);

		unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		nothing.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothing.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public async Task PostCancel_GameWithAnUnsentRating_AnswersNoContentAndTheGameShowsNoSendStatus()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);

		var cancelled = await client.PostAsync($"/api/games/{id}/owner-values/rating/cancel", null, TestContext.Current.CancellationToken);

		cancelled.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerRating").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerRatingStatus").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task PutWeightVote_BggGame_AnswersNoContentAndTheGameShowsTheVoteAsPendingWithTheRatingUntouched()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerWeightVote").GetInt32().ShouldBe(3);
		game.RootElement.GetProperty("ownerWeightStatus").GetString().ShouldBe("pending");
		game.RootElement.GetProperty("ownerWeightWaitsForBgg").GetBoolean().ShouldBeFalse();
		game.RootElement.GetProperty("ownerRatingStatus").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Theory]
	[Trait("AC", "194UC2")]
	[InlineData("2.5")]
	[InlineData("0")]
	[InlineData("6")]
	[InlineData("null")]
	public async Task PutWeightVote_VoteNotAllowed_AnswersConflictWithTheReasonCodeAndKeepsTheGame(string weightVote)
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		using var content = new StringContent($"{{\"weightVote\":{weightVote}}}", System.Text.Encoding.UTF8, "application/json");

		var refused = await client.PutAsync($"/api/games/{id}/owner-values/weight", content, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"weight-vote-not-allowed"}""");
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerWeightStatus").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "194UC2")]
	public async Task PutAndDeleteWeightVote_GameAddedByHand_AnswerConflictWithTheReasonCode()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var created = await client.PostAsJsonAsync("/api/games", new { name = "Homebrew" }, TestContext.Current.CancellationToken);
		var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.GetGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/weight", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await saved.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"weight-vote-needs-bgg-game"}""");
		cleared.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await cleared.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"weight-vote-needs-bgg-game"}""");
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task DeleteWeightVote_GameWithAVote_AnswersNoContentAndTheGameShowsNoVoteAsPending()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);

		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/weight", TestContext.Current.CancellationToken);

		cleared.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerWeightVote").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerWeightStatus").GetString().ShouldBe("pending");
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task PutAndDeleteWeightVote_UnknownGame_AnswerNotFound()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = Guid.NewGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/weight", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		cleared.StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task PostWeightRetryAndCancel_UnknownGameAnswersNotFoundAndAGameWithNoUnsentVoteAnswersConflict()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);

		var unknownRetry = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/weight/retry", null, TestContext.Current.CancellationToken);
		var nothingRetry = await client.PostAsync($"/api/games/{id}/owner-values/weight/retry", null, TestContext.Current.CancellationToken);
		var unknownCancel = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/weight/cancel", null, TestContext.Current.CancellationToken);
		var nothingCancel = await client.PostAsync($"/api/games/{id}/owner-values/weight/cancel", null, TestContext.Current.CancellationToken);

		unknownRetry.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		unknownCancel.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		nothingRetry.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothingRetry.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
		nothingCancel.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothingCancel.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task PostWeightCancel_GameWithAnUnsentVote_AnswersNoContentAndLeavesTheRatingSend()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/rating", new { rating = 8 }, TestContext.Current.CancellationToken);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);

		var cancelled = await client.PostAsync($"/api/games/{id}/owner-values/weight/cancel", null, TestContext.Current.CancellationToken);

		cancelled.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerWeightVote").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerWeightStatus").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerRating").GetDecimal().ShouldBe(8m);
		game.RootElement.GetProperty("ownerRatingStatus").GetString().ShouldBe("pending");
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task PutAgeVote_BggGame_AnswersNoContentAndTheGameShowsTheVoteAsPendingWithTheOtherVotesUntouched()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerAgeVote").GetInt32().ShouldBe(10);
		game.RootElement.GetProperty("ownerAgeStatus").GetString().ShouldBe("pending");
		game.RootElement.GetProperty("ownerAgeWaitsForBgg").GetBoolean().ShouldBeFalse();
		game.RootElement.GetProperty("ownerWeightVote").GetInt32().ShouldBe(3);
		game.RootElement.GetProperty("ownerWeightStatus").GetString().ShouldBe("pending");
	}

	[Theory]
	[Trait("AC", "195UC2")]
	[InlineData("7")]
	[InlineData("0")]
	[InlineData("22")]
	[InlineData("10.5")]
	[InlineData("null")]
	public async Task PutAgeVote_AgeNotAllowed_AnswersConflictWithTheReasonCodeAndKeepsTheGame(string ageVote)
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		using var content = new StringContent($"{{\"ageVote\":{ageVote}}}", System.Text.Encoding.UTF8, "application/json");

		var refused = await client.PutAsync($"/api/games/{id}/owner-values/age", content, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"age-vote-not-allowed"}""");
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerAgeStatus").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "195UC2")]
	public async Task PutAndDeleteAgeVote_GameAddedByHand_AnswerConflictWithTheReasonCode()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var created = await client.PostAsJsonAsync("/api/games", new { name = "Homebrew" }, TestContext.Current.CancellationToken);
		var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.GetGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/age", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await saved.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"age-vote-needs-bgg-game"}""");
		cleared.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await cleared.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"age-vote-needs-bgg-game"}""");
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public async Task DeleteAgeVote_GameWithAVote_AnswersNoContentAndTheGameShowsNoVoteAsPending()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);

		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/age", TestContext.Current.CancellationToken);

		cleared.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerAgeVote").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerAgeStatus").GetString().ShouldBe("pending");
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task PutAndDeleteAgeVote_UnknownGame_AnswerNotFound()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = Guid.NewGuid();

		var saved = await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);
		var cleared = await client.DeleteAsync($"/api/games/{id}/owner-values/age", TestContext.Current.CancellationToken);

		saved.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		cleared.StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task PostAgeRetryAndCancel_UnknownGameAnswersNotFoundAndAGameWithNoUnsentVoteAnswersConflict()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);

		var unknownRetry = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/age/retry", null, TestContext.Current.CancellationToken);
		var nothingRetry = await client.PostAsync($"/api/games/{id}/owner-values/age/retry", null, TestContext.Current.CancellationToken);
		var unknownCancel = await client.PostAsync($"/api/games/{Guid.NewGuid()}/owner-values/age/cancel", null, TestContext.Current.CancellationToken);
		var nothingCancel = await client.PostAsync($"/api/games/{id}/owner-values/age/cancel", null, TestContext.Current.CancellationToken);

		unknownRetry.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		unknownCancel.StatusCode.ShouldBe(HttpStatusCode.NotFound);
		nothingRetry.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothingRetry.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
		nothingCancel.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await nothingCancel.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"nothing-to-send"}""");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task PostAgeCancel_GameWithAnUnsentVote_AnswersNoContentAndLeavesTheWeightSend()
	{
		await using var factory = await StartAsync();
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/weight", new { weightVote = 3 }, TestContext.Current.CancellationToken);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);

		var cancelled = await client.PostAsync($"/api/games/{id}/owner-values/age/cancel", null, TestContext.Current.CancellationToken);

		cancelled.StatusCode.ShouldBe(HttpStatusCode.NoContent);
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerAgeVote").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerAgeStatus").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerWeightVote").GetInt32().ShouldBe(3);
		game.RootElement.GetProperty("ownerWeightStatus").GetString().ShouldBe("pending");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task PostAgeCancel_ClearWhoseMaximumAgeWasRecorded_AnswersConflictWithTheReasonCodeAndKeepsTheGameExactly()
	{
		var database = await _postgres.CreateDatabaseAsync();
		var jobsDatabase = await _postgres.CreateDatabaseAsync();
		await using var factory = new ApiFactory(database, jobsDatabase);
		using var client = factory.CreateClient();
		var id = await AddBggGameAsync(client);
		await client.PutAsJsonAsync($"/api/games/{id}/owner-values/age", new { ageVote = 10 }, TestContext.Current.CancellationToken);
		await client.DeleteAsync($"/api/games/{id}/owner-values/age", TestContext.Current.CancellationToken);
		await using (var connection = new Npgsql.NpgsqlConnection(jobsDatabase))
		{
			await connection.OpenAsync(TestContext.Current.CancellationToken);
			await using var command = new Npgsql.NpgsqlCommand(
				"update bgg_write_requests set kept_maximum_age = 14, maximum_age_read_at = now() where kind = 'age' and status = 'queued'",
				connection);
			await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
		}

		var refused = await client.PostAsync($"/api/games/{id}/owner-values/age/cancel", null, TestContext.Current.CancellationToken);

		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("""{"reason":"age-clear-reached-bgg"}""");
		using var game = JsonDocument.Parse(await client.GetStringAsync($"/api/games/{id}", TestContext.Current.CancellationToken));
		game.RootElement.GetProperty("ownerAgeVote").ValueKind.ShouldBe(JsonValueKind.Null);
		game.RootElement.GetProperty("ownerAgeStatus").GetString().ShouldBe("pending");
	}

	private static async Task<Guid> AddBggGameAsync(HttpClient client)
	{
		var created = await client.PostAsJsonAsync("/api/games/from-bgg", new { name = "Azul", bggId = 230802 }, TestContext.Current.CancellationToken);
		using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
		return body.RootElement.GetProperty("id").GetGuid();
	}

	private async Task<ApiFactory> StartAsync() =>
		new(await _postgres.CreateDatabaseAsync(), await _postgres.CreateDatabaseAsync());
}