using BggIntegration.Domain.Models;
using BggIntegration.Infrastructure.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using System.Net;
using System.Text.Json.Nodes;
using Xunit;
using static BggIntegration.Infrastructure.Tests.Http.FakeBggHandler;

namespace BggIntegration.Infrastructure.Tests.Http;

public sealed class BggWriteHttpClientTests
{
	private const string _username = "qa-user";
	private const string _password = "hunter2-secret";
	private const string _bearerToken = "qa-token";
	private const string _lookupStep = "collection item id lookup";

	private readonly FakeBggHandler _handler = new();
	private readonly FakeTimeProvider _time = new();
	private readonly RecordingLogger<BggWriteHttpClient> _logger = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	private static string ItemBody(decimal rating) =>
		$$$"""{"item":{"collid":555,"comment":"Keeps the table","pp_currency":"USD","status":{"own":true},"rating":{{{rating.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},"rating_tstamp":"2026-12-01"}}""";

	[Fact]
	[Trait("AC", "100UC1")]
	public async Task AddToCollectionAsync_NoSession_LogsInAddsAndLooksUp()
	{
		_handler.Script(
			"login",
			Login("SessionID=first; path=/", "bggusername=someone-else; path=/", "SessionID=second; path=/; HttpOnly", "bggpassword=pw-cookie"));
		_handler.Script("lookup", Lookup(13, 555));

		var collId = await CreateClient().AddToCollectionAsync(13, "Wingspan", Token);

		collId.ShouldBe(555);
		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "add", "lookup"]);

		var login = _handler.Of("login").Single();
		login.ContentType.ShouldBe("application/json");
		login.Headers["Accept"].ShouldBe("application/json");
		login.Body.ShouldBe($$$"""{"credentials":{"username":"{{{_username}}}","password":"{{{_password}}}"}}""");

		var add = _handler.Of("add").Single();
		add.ContentType.ShouldBe("application/json");
		add.Headers["Accept"].ShouldBe("application/json");
		add.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		add.Cookie.ShouldBe("SessionID=second; bggusername=qa-user; bggpassword=pw-cookie");
		add.Body.ShouldBe(
			"""{"item":{"collid":0,"pp_currency":"USD","cv_currency":"USD","objecttype":"thing","objectid":"13","status":{"own":true},"objectname":"Wingspan","acquisitiondate":null,"invdate":null}}""");

		var lookup = _handler.Of("lookup").Single();
		lookup.Query.ShouldBe("?username=qa-user&id=13&own=1");
		lookup.Headers["Authorization"].ShouldBe("Bearer qa-token");
	}

	[Fact]
	[Trait("AC", "100UC2")]
	public async Task Writes_OneSession_LogInOnceAndShareTheCookie()
	{
		var client = CreateClient();

		await client.AddToCollectionAsync(13, "Wingspan", Token);
		await client.RemoveFromCollectionAsync(555, Token);

		_handler.Count("login").ShouldBe(1);
		var remove = _handler.Of("remove").Single();
		remove.Path.ShouldBe("/api/collectionitem/555");
		remove.Headers["Accept"].ShouldBe("application/json");
		remove.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		remove.Cookie.ShouldBe(_handler.Of("add").Single().Cookie);
	}

	[Theory]
	[Trait("AC", "192UC1")]
	[InlineData("1")]
	[InlineData("4.5")]
	[InlineData("10")]
	public async Task SetRatingAsync_RatingInSteps_SendsIt(string rating)
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(6)));

		await CreateClient().SetRatingAsync(555, decimal.Parse(rating, System.Globalization.CultureInfo.InvariantCulture), Token);

		JsonNode.Parse(_handler.Of("rating").Single().Body)!["item"]!["rating"]!.GetValue<decimal>()
			.ShouldBe(decimal.Parse(rating, System.Globalization.CultureInfo.InvariantCulture));
	}

	[Theory]
	[Trait("AC", "192UC2")]
	[InlineData("0")]
	[InlineData("0.5")]
	[InlineData("7.3")]
	[InlineData("10.5")]
	[InlineData("11")]
	[InlineData("-1")]
	public async Task SetRatingAsync_RatingNotInSteps_ThrowsBeforeAnyCall(string rating)
	{
		await Should.ThrowAsync<ArgumentOutOfRangeException>(
			() => CreateClient().SetRatingAsync(555, decimal.Parse(rating, System.Globalization.CultureInfo.InvariantCulture), Token));

		_handler.Requests.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_ItemWithOtherFields_SendsTheWholeItemWithOnlyTheRatingChanged()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(6)));

		await CreateClient().SetRatingAsync(555, 8.5m, Token);

		var put = _handler.Of("rating").Single();
		put.Path.ShouldBe("/api/collectionitem/555");
		put.ContentType.ShouldBe("application/json");
		put.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		put.Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		JsonNode.DeepEquals(JsonNode.Parse(put.Body), JsonNode.Parse(ItemBody(8.5m))).ShouldBeTrue();
		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "item", "rating"]);
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task SetRatingAsync_NullRating_SendsTheWholeItemWithRatingZero()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(6)));

		await CreateClient().SetRatingAsync(555, null, Token);

		JsonNode.DeepEquals(JsonNode.Parse(_handler.Of("rating").Single().Body), JsonNode.Parse(ItemBody(0))).ShouldBeTrue();
	}

	[Theory]
	[Trait("AC", "192UC7")]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task SetRatingAsync_ItemReadSessionRejected_LogsInAgainAndRepeatsTheRead(HttpStatusCode rejection)
	{
		_handler.Script("item", Json(rejection, "Unauthorized"), Answer(HttpStatusCode.OK, ItemBody(6)));

		await CreateClient().SetRatingAsync(555, 8m, Token);

		_handler.Count("login").ShouldBe(2);
		_handler.Of("item").Count.ShouldBe(2);
		_handler.Of("rating").Single().Cookie.ShouldBe("SessionID=session-2; bggusername=qa-user");
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_ItemNotFound_ThrowsAWriteExceptionForTheRatingStepAndSendsNothing()
	{
		_handler.Script("item", Json(HttpStatusCode.NotFound, "Not found"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.Step.ShouldBe("rating");
		_handler.Count("rating").ShouldBe(0);
	}

	[Theory]
	[Trait("AC", "192UC7")]
	[InlineData("<html>nothing</html>")]
	[InlineData("{\"message\":\"no item\"}")]
	public async Task SetRatingAsync_AnswerHasNoItem_ThrowsAWriteExceptionForTheRatingStep(string body)
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, body));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.Step.ShouldBe("rating");
		_handler.Count("rating").ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_PutAnswerIsNotItemUpdated_ThrowsAWriteExceptionForTheRatingStep()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(6)));
		_handler.Script("rating", Json(HttpStatusCode.OK, "Something else"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.Step.ShouldBe("rating");
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task ReadRatingAsync_ItemHasARating_ReturnsIt()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(7.5m)));

		(await CreateClient().ReadRatingAsync(555, Token)).ShouldBe(7.5m);
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task ReadRatingAsync_ItemHasRatingZero_ReturnsNull()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(0)));

		(await CreateClient().ReadRatingAsync(555, Token)).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "100UC3")]
	public async Task Writes_StartedTogetherWithNoSession_LogInOnce()
	{
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		_handler.BeforeLoginAnswer = () => release.Task;
		var client = CreateClient();

		var add = client.AddToCollectionAsync(13, "Wingspan", Token);
		var remove = client.RemoveFromCollectionAsync(555, Token);
		await WaitUntilAsync(() => _handler.Count("login") == 1);
		await SettleAsync();

		release.SetResult();
		await add;
		await remove;

		_handler.Count("login").ShouldBe(1);
		_handler.Of("add").Single().Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		_handler.Of("remove").Single().Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
	}

	[Theory]
	[Trait("AC", "100UC4")]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task AddToCollectionAsync_SessionRejected_LogsInAgainAndRepeatsTheAdd(HttpStatusCode rejection)
	{
		_handler.Script("add", Json(rejection, "Unauthorized"), Json(HttpStatusCode.OK, "Item saved"));
		_handler.Script("lookup", Lookup(13, 777));

		var collId = await CreateClient().AddToCollectionAsync(13, "Wingspan", Token);

		collId.ShouldBe(777);
		_handler.Count("login").ShouldBe(2);
		var adds = _handler.Of("add");
		adds.Count.ShouldBe(2);
		adds[0].Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		adds[1].Cookie.ShouldBe("SessionID=session-2; bggusername=qa-user");
	}

	[Theory]
	[Trait("AC", "100UC5")]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task RemoveFromCollectionAsync_SessionRejected_LogsInAgainAndRepeatsTheRemove(HttpStatusCode rejection)
	{
		_handler.Script("remove", Json(rejection, "Unauthorized"), Json(HttpStatusCode.OK, "Item removed from collection"));

		await CreateClient().RemoveFromCollectionAsync(555, Token);

		_handler.Count("login").ShouldBe(2);
		var removes = _handler.Of("remove");
		removes.Count.ShouldBe(2);
		removes[0].Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		removes[1].Cookie.ShouldBe("SessionID=session-2; bggusername=qa-user");
	}

	[Theory]
	[Trait("AC", "100UC6")]
	[InlineData("add")]
	[InlineData("remove")]
	public async Task Write_RejectedAfterNewLogin_FailsWithTwoLoginsInTotal(string step)
	{
		var rejected = Json(HttpStatusCode.Unauthorized, "Unauthorized");
		_handler.Script(step, rejected, rejected, rejected);

		var exception = await Should.ThrowAsync<BggWriteException>(() => WriteAsync(CreateClient(), step));

		exception.Step.ShouldBe(step);
		_handler.Count("login").ShouldBe(2);
		_handler.Count(step).ShouldBe(2);
	}

	[Theory]
	[Trait("AC", "100UC7")]
	[InlineData("add")]
	[InlineData("remove")]
	public async Task Write_LoginRejected_FailsWithLoginStepAndSendsNoWrite(string step)
	{
		_handler.Script("login", Json(HttpStatusCode.BadRequest, "Invalid credentials"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => WriteAsync(CreateClient(), step));

		exception.Step.ShouldBe("login");
		_handler.Requests.Select(r => r.Route).ShouldBe(["login"]);
	}

	[Fact]
	[Trait("AC", "100UC8")]
	public async Task AddToCollectionAsync_LookupAcceptedThenListed_WaitsBetweenAttempts()
	{
		_handler.Script("lookup", Answer(HttpStatusCode.Accepted), Lookup(13, 555));

		var add = CreateClient().AddToCollectionAsync(13, "Wingspan", Token);
		await WaitUntilAsync(() => _handler.Count("lookup") == 1);
		await SettleAsync();
		_time.Advance(TimeSpan.FromSeconds(3));
		await SettleAsync();

		add.IsCompleted.ShouldBeFalse();
		_handler.Count("lookup").ShouldBe(1);

		_time.Advance(TimeSpan.FromSeconds(1));

		(await add).ShouldBe(555);
		_handler.Count("lookup").ShouldBe(2);
	}

	[Theory]
	[Trait("AC", "100UC9")]
	[InlineData(HttpStatusCode.Accepted, "")]
	[InlineData(HttpStatusCode.OK, "<items totalitems=\"0\"/>")]
	public async Task AddToCollectionAsync_LookupNeverListsTheItem_FailsAfterFiveLookups(HttpStatusCode status, string body)
	{
		_handler.Script("lookup", Enumerable.Repeat(Answer(status, body), 10).ToArray());

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => AdvanceUntilCompleteAsync(CreateClient().AddToCollectionAsync(13, "Wingspan", Token)));

		exception.Step.ShouldBe(_lookupStep);
		_handler.Count("lookup").ShouldBe(5);
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_ItemListed_ReturnsItsIdWithoutLoginOrWrite()
	{
		_handler.Script("lookup", Lookup(13, 555));

		var collId = await CreateClient().FindCollectionItemIdAsync(13, Token);

		collId.ShouldBe(555);
		_handler.Requests.Select(r => r.Route).ShouldBe(["lookup"]);
		_handler.Of("lookup").Single().Headers["Authorization"].ShouldBe("Bearer qa-token");
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_LookupAcceptedThenListed_WaitsAndReturnsTheId()
	{
		_handler.Script("lookup", Answer(HttpStatusCode.Accepted), Lookup(13, 555));

		var find = CreateClient().FindCollectionItemIdAsync(13, Token);
		await WaitUntilAsync(() => _handler.Count("lookup") == 1);
		await SettleAsync();
		_time.Advance(TimeSpan.FromSeconds(4));

		(await find).ShouldBe(555);
		_handler.Count("lookup").ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "112UC4")]
	public async Task FindCollectionItemIdAsync_ItemNotListed_ReturnsNullAfterOneLookup()
	{
		_handler.Script("lookup", Answer(HttpStatusCode.OK, "<items totalitems=\"0\"/>"));

		var collId = await CreateClient().FindCollectionItemIdAsync(13, Token);

		collId.ShouldBeNull();
		_handler.Count("lookup").ShouldBe(1);
	}

	[Fact]
	[Trait("AC", "112UC4")]
	public async Task FindCollectionItemIdAsync_LookupNeverReady_FailsWithTheLookupStep()
	{
		_handler.Script("lookup", Enumerable.Repeat(Answer(HttpStatusCode.Accepted), 10).ToArray());

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => AdvanceUntilCompleteAsync(CreateClient().FindCollectionItemIdAsync(13, Token)));

		exception.Step.ShouldBe(_lookupStep);
		_handler.Count("lookup").ShouldBe(5);
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_LookupAnswersError_FailsWithTheLookupStep()
	{
		_handler.Script("lookup", Json(HttpStatusCode.InternalServerError, "Boom"));

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => CreateClient().FindCollectionItemIdAsync(13, Token));

		exception.Step.ShouldBe(_lookupStep);
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_NoBearerToken_FailsBeforeAnyRequest()
	{
		var client = new BggWriteHttpClient(
			new HttpClient(_handler) { BaseAddress = new Uri("http://bgg.test/") },
			new BggSession(),
			Options.Create(new BggSettings { Username = _username, Password = _password }),
			_time,
			_logger);

		var exception = await Should.ThrowAsync<BggWriteException>(() => client.FindCollectionItemIdAsync(13, Token));

		exception.Step.ShouldBe(_lookupStep);
		_handler.Requests.ShouldBeEmpty();
	}

	[Theory]
	[Trait("AC", "100UC10")]
	[InlineData("add", HttpStatusCode.InternalServerError, "Boom")]
	[InlineData("add", HttpStatusCode.OK, "Something else")]
	[InlineData("remove", HttpStatusCode.InternalServerError, "Boom")]
	[InlineData("remove", HttpStatusCode.OK, "Something else")]
	public async Task Write_UnexpectedAnswer_FailsWithTheStep(string step, HttpStatusCode status, string message)
	{
		_handler.Script(step, Json(status, message));

		var exception = await Should.ThrowAsync<BggWriteException>(() => WriteAsync(CreateClient(), step));

		exception.Step.ShouldBe(step);
		exception.Message.ShouldContain($"BGG {step} failed with status {(int)status}");
	}

	[Fact]
	[Trait("AC", "100UC10")]
	public async Task AddToCollectionAsync_LookupAnswersError_FailsAtOnceWithTheLookupStep()
	{
		_handler.Script("lookup", Json(HttpStatusCode.InternalServerError, "Boom"));

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => CreateClient().AddToCollectionAsync(13, "Wingspan", Token));

		exception.Step.ShouldBe(_lookupStep);
		_handler.Count("lookup").ShouldBe(1);
	}

	[Theory]
	[Trait("AC", "100UC11")]
	[InlineData("login", "login", HttpStatusCode.OK, "<title>Just a moment...</title>")]
	[InlineData("add", "add", HttpStatusCode.Forbidden, "<html>Security Verification</html>")]
	[InlineData("lookup", _lookupStep, HttpStatusCode.OK, "<script src=\"/cdn-cgi/challenge-platform/cf-chl-bypass\"></script>")]
	[InlineData("remove", "remove", HttpStatusCode.OK, "<title>Just a moment...</title>")]
	public async Task Step_AnswersChallengePage_FailsWithTheStepAndNoNewLogin(string route, string step, HttpStatusCode status, string body)
	{
		_handler.Script(route, Answer(status, body));
		var client = CreateClient();

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => route == "remove" ? client.RemoveFromCollectionAsync(555, Token) : client.AddToCollectionAsync(13, "Wingspan", Token));

		exception.Step.ShouldBe(step);
		exception.Message.ShouldContain("challenge");
		_handler.Count("login").ShouldBe(1);
	}

	[Fact]
	[Trait("AC", "100UC12")]
	public async Task Failures_BodiesRepeatSecrets_NeitherLogsNorMessagesHoldThem()
	{
		const string sessionValue = "sess-token-xyz";
		const string passwordCookieValue = "pw-cookie-abc";
		var leak = $"{_password} {sessionValue} {passwordCookieValue}";
		string[] secrets = [_password, sessionValue, passwordCookieValue];
		var exceptions = new List<Exception>();

		_handler.Script("login", Login($"SessionID={sessionValue}; path=/", $"bggpassword={passwordCookieValue}; path=/"));
		_handler.Script("add", Json(HttpStatusCode.InternalServerError, leak));
		_handler.Script("remove", Answer(HttpStatusCode.InternalServerError, $"<html>failed {leak}</html>"));
		_handler.Script("lookup", Json(HttpStatusCode.InternalServerError, leak));
		var client = CreateClient();

		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.AddToCollectionAsync(13, "Wingspan", Token)));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.RemoveFromCollectionAsync(555, Token)));
		_handler.Script("add", Json(HttpStatusCode.OK, "Item saved"));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.AddToCollectionAsync(13, "Wingspan", Token)));

		var rejectingHandler = new FakeBggHandler();
		rejectingHandler.Script("login", Json(HttpStatusCode.BadRequest, $"bad password {_password}"));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(
			() => CreateClient(rejectingHandler).AddToCollectionAsync(13, "Wingspan", Token)));

		foreach (var exception in exceptions)
		{
			for (var current = exception; current is not null; current = current.InnerException)
			{
				AssertHoldsNoSecret(current.Message, secrets);
			}
		}

		_logger.Entries.ShouldNotBeEmpty();
		foreach (var entry in _logger.Entries)
		{
			AssertHoldsNoSecret(entry, secrets);
		}
	}

	[Fact]
	[Trait("AC", "100UC12")]
	public async Task Failure_SecretCrossesTheSummaryCut_MessageHoldsNoPartOfIt()
	{
		var padding = new string('x', 195);
		_handler.Script("add", Answer(HttpStatusCode.InternalServerError, padding + _password));

		var exception = await Should.ThrowAsync<BggWriteException>(
			() => CreateClient().AddToCollectionAsync(13, "Wingspan", Token));

		exception.Message.ShouldNotContain(_password[..3]);
		exception.Message.ShouldContain("***");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Failures_BodiesRepeatTheAccount_MessagesHoldNoUsernameTokenPasswordOrCookie()
	{
		const string sessionValue = "sess-token-xyz";
		string[] secrets = [_username, _username.ToUpperInvariant(), _password, _bearerToken, sessionValue];
		var leak = string.Join(' ', secrets);
		// A rejected login leaves no session cookie, so its answer can repeat only the configured values
		var loginLeak = string.Join(' ', secrets.Where(secret => secret != sessionValue));
		var exceptions = new List<Exception>();
		_handler.Script("login", Login($"SessionID={sessionValue}; path=/"));
		_handler.Script("add", Json(HttpStatusCode.InternalServerError, leak));
		_handler.Script("remove", Answer(HttpStatusCode.InternalServerError, $"<html>failed {leak}</html>"));
		_handler.Script("lookup", Json(HttpStatusCode.InternalServerError, leak));
		var client = CreateClient();

		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.AddToCollectionAsync(13, "Wingspan", Token)));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.RemoveFromCollectionAsync(555, Token)));
		_handler.Script("add", Json(HttpStatusCode.OK, "Item saved"));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(() => client.AddToCollectionAsync(13, "Wingspan", Token)));

		var rejectingHandler = new FakeBggHandler();
		rejectingHandler.Script("login", Json(HttpStatusCode.BadRequest, loginLeak));
		exceptions.Add(await Should.ThrowAsync<BggWriteException>(
			() => CreateClient(rejectingHandler).AddToCollectionAsync(13, "Wingspan", Token)));

		foreach (var exception in exceptions)
		{
			exception.Message.ShouldContain("***");
			AssertHoldsNoSecret(exception.ToString(), secrets);
		}
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Failure_UsernameHoldsThePassword_MasksTheUsernameWhole()
	{
		var username = $"meeple-{_password}-fan";
		var client = new BggWriteHttpClient(
			new HttpClient(_handler) { BaseAddress = new Uri("http://bgg.test/") },
			new BggSession(),
			Options.Create(new BggSettings { Username = username, Password = _password, BearerToken = _bearerToken }),
			_time,
			_logger);
		_handler.Script("lookup", Json(HttpStatusCode.InternalServerError, username));

		var exception = await Should.ThrowAsync<BggWriteException>(() => client.FindCollectionItemIdAsync(13, Token));

		exception.Message.ShouldEndWith(": ***");
	}

	[Theory]
	[Trait("AC", "194UC1")]
	[InlineData(1, 844145)]
	[InlineData(3, 844147)]
	[InlineData(5, 844149)]
	public async Task SetWeightVoteAsync_LevelFromOneToFive_AnswersTheColumnOfThatLevel(int level, long column)
	{
		_handler.Script("pollview", PollView("w1"));

		await CreateClient().SetWeightVoteAsync(13, level, Token);

		_handler.Of("pollvote").Single().Body.ShouldBe($$$"""{"pollid":"w1","action":"answer","q90859r844150":"c{{{column}}}r844150"}""");
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task SetWeightVoteAsync_Level_LooksUpThePollThenPostsTheAnswerWithTheSessionAndTheWriteHeaders()
	{
		_handler.Script("pollview", PollView("w1"));

		await CreateClient().SetWeightVoteAsync(13, 3, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollvote"]);
		var view = _handler.Of("pollview").Single();
		view.Query.ShouldBe("?action=view&itempolltype=boardgameweight&objectid=13&objecttype=thing");
		view.Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		var vote = _handler.Of("pollvote").Single();
		vote.Method.ShouldBe("POST");
		vote.ContentType.ShouldBe("application/json");
		vote.Headers["Accept"].ShouldBe("application/json");
		vote.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		vote.Headers["Origin"].ShouldBe("http://bgg.test");
		vote.Cookie.ShouldBe(view.Cookie);
	}

	[Theory]
	[Trait("AC", "194UC2")]
	[InlineData(0)]
	[InlineData(6)]
	[InlineData(-1)]
	[InlineData(844145)]
	public async Task SetWeightVoteAsync_LevelOutsideOneToFive_ThrowsBeforeAnyCall(int level)
	{
		await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateClient().SetWeightVoteAsync(13, level, Token));

		_handler.Requests.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task SetWeightVoteAsync_NullVote_PostsTheClearToThePollEndpoint()
	{
		_handler.Script("pollview", PollView("w1"));

		await CreateClient().SetWeightVoteAsync(13, null, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollclear"]);
		var clear = _handler.Of("pollclear").Single();
		clear.Body.ShouldBe("""{"pollid":"w1","action":"clear"}""");
		clear.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		clear.Headers["Origin"].ShouldBe("http://bgg.test");
	}

	[Theory]
	[Trait("AC", "194UC4")]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task SetWeightVoteAsync_PollLookupSessionRejected_LogsInAgainAndRepeatsTheLookup(HttpStatusCode rejection)
	{
		_handler.Script("pollview", Json(rejection, "Unauthorized"), PollView("w1"));

		await CreateClient().SetWeightVoteAsync(13, 3, Token);

		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollview").Select(r => r.Cookie).ShouldBe(["SessionID=session-1; bggusername=qa-user", "SessionID=session-2; bggusername=qa-user"]);
		_handler.Of("pollvote").Single().Cookie.ShouldBe("SessionID=session-2; bggusername=qa-user");
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task SetWeightVoteAsync_PollLookupSignedOutOnce_LogsInAgainAndRepeatsTheLookup()
	{
		_handler.Script("pollview", Answer(HttpStatusCode.OK, "<html>requires you to login</html>"), PollView("w1"));

		await CreateClient().SetWeightVoteAsync(13, 3, Token);

		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollvote").Count.ShouldBe(1);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_PollLookupSignedOutTwice_FailsForTheWeightVoteStepAndSendsNoVote()
	{
		_handler.Script("pollview", Answer(HttpStatusCode.OK, "<html>requires you to login</html>"), Answer(HttpStatusCode.OK, "<html>requires you to login</html>"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetWeightVoteAsync(13, 3, Token));

		exception.Step.ShouldBe("weight vote");
		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollvote").ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_PollLookupNotFound_FailsForTheWeightVoteStepAsAWriteFailureAndSendsNoVote()
	{
		_handler.Script("pollview", Answer(HttpStatusCode.NotFound, "no poll"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetWeightVoteAsync(13, 3, Token));

		exception.ShouldNotBeOfType<BggOwnerValuesReadException>();
		exception.Step.ShouldBe("weight vote");
		_handler.Of("pollvote").ShouldBeEmpty();
	}

	[Theory]
	[Trait("AC", "194UC5")]
	[InlineData("<html>requires you to login</html>")]
	[InlineData("{}")]
	public async Task SetWeightVoteAsync_AnswerOfOkWithNoPollTwice_FailsAfterOneNewLoginAndOneRepeat(string body)
	{
		_handler.Script("pollview", PollView("w1"));
		_handler.Script("pollvote", Answer(HttpStatusCode.OK, body), Answer(HttpStatusCode.OK, body));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetWeightVoteAsync(13, 3, Token));

		exception.Step.ShouldBe("weight vote");
		exception.Message.ShouldContain("was not stored");
		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollvote").Select(r => r.Cookie).ShouldBe(["SessionID=session-1; bggusername=qa-user", "SessionID=session-2; bggusername=qa-user"]);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_AnswerOfOkWithNoPollOnce_LogsInAgainAndRepeatsTheVote()
	{
		_handler.Script("pollview", PollView("w1"));
		_handler.Script("pollvote", Answer(HttpStatusCode.OK, "<html>requires you to login</html>"), Answer(HttpStatusCode.OK, """{"poll":{"pollid":"w1"}}"""));

		await CreateClient().SetWeightVoteAsync(13, 3, Token);

		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollvote").Count.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_VoteRefusedWithAnotherStatus_FailsWithTheStatusAndNoRepeat()
	{
		_handler.Script("pollview", PollView("w1"));
		_handler.Script("pollvote", Answer(HttpStatusCode.BadRequest, "bad"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetWeightVoteAsync(13, 3, Token));

		exception.Message.ShouldContain("400");
		_handler.Of("pollvote").Count.ShouldBe(1);
		_handler.Count("login").ShouldBe(1);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_BggUnavailableAtTheVote_ThrowsTheUnavailableFailure()
	{
		_handler.Script("pollview", PollView("w1"));
		_handler.Script("pollvote", Answer(HttpStatusCode.ServiceUnavailable, "down"));

		await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().SetWeightVoteAsync(13, 3, Token));
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task ReadWeightVoteAsync_VoteOnRowOfTheWeightPoll_ReturnsTheLevel()
	{
		ScriptOwnerReads();

		var vote = await CreateClient().ReadWeightVoteAsync(13, Token);

		vote.ShouldBe(2);
		_handler.Of("pollview").Single().Query.ShouldBe("?action=view&itempolltype=boardgameweight&objectid=13&objecttype=thing");
	}

	[Fact]
	[Trait("AC", "191UC7")]
	public async Task ReadOwnerValuesAsync_WeightPollUnanswered_KeepsTheOtherValues()
	{
		ScriptOwnerReads(weightAnswers: "");

		var values = await CreateClient().ReadOwnerValuesAsync(13, 555, Token);

		values.Rating.ShouldBe(8.5m);
		values.WeightVote.ShouldBeNull();
		values.AgeVote.ShouldBe(10);
		values.BestPlayerCounts.ShouldBe(["4"]);
		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "item", "pollview", "pollresults", "pollview", "pollresults", "pollview", "pollresults"]);
	}

	[Fact]
	[Trait("AC", "191UC7")]
	public async Task ReadOwnerValuesAsync_SignedInSession_SendsTheSessionCookieAndTheReadUrls()
	{
		ScriptOwnerReads();

		await CreateClient().ReadOwnerValuesAsync(13, 555, Token);

		var item = _handler.Of("item").Single();
		item.Path.ShouldBe("/api/collectionitem/555");
		item.Headers["Accept"].ShouldBe("application/json");
		item.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		item.Cookie.ShouldBe("SessionID=session-1; bggusername=qa-user");
		_handler.Of("pollview").Select(r => r.Query).ShouldBe(
		[
			"?action=view&itempolltype=boardgameweight&objectid=13&objecttype=thing",
			"?action=view&itempolltype=playerage&objectid=13&objecttype=thing",
			"?action=view&itempolltype=numplayers&objectid=13&objecttype=thing",
		]);
		_handler.Of("pollresults").Select(r => r.Query).ShouldBe(["?action=results&pollid=w1", "?action=results&pollid=a1", "?action=results&pollid=n1"]);
		_handler.Requests.Where(r => r.Route != "login").ShouldAllBe(r => r.Cookie == item.Cookie);
	}

	[Theory]
	[Trait("AC", "191UC6")]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task ReadOwnerValuesAsync_SessionRejected_LogsInAgainAndRepeatsTheRead(HttpStatusCode rejection)
	{
		ScriptOwnerReads();
		_handler.Script("item", Json(rejection, "Unauthorized"), OwnerItem());

		var values = await CreateClient().ReadOwnerValuesAsync(13, 555, Token);

		values.Rating.ShouldBe(8.5m);
		_handler.Count("login").ShouldBe(2);
		_handler.Of("item").Select(r => r.Cookie).ShouldBe(["SessionID=session-1; bggusername=qa-user", "SessionID=session-2; bggusername=qa-user"]);
	}

	[Fact]
	[Trait("AC", "191UC6")]
	public async Task ReadOwnerValuesAsync_PollAnswersSignedOutOnce_LogsInAgainAndRepeatsThatCall()
	{
		ScriptOwnerReads();
		_handler.Script("pollview", Answer(HttpStatusCode.OK, "<html>requires you to login</html>"), PollView("w1"), PollView("a1"), PollView("n1"));

		var values = await CreateClient().ReadOwnerValuesAsync(13, 555, Token);

		values.WeightVote.ShouldBe(2);
		_handler.Count("login").ShouldBe(2);
		_handler.Of("pollview").Count.ShouldBe(4);
	}

	[Fact]
	[Trait("AC", "191UC6")]
	public async Task ReadOwnerValuesAsync_PollAnswersSignedOutTwice_FailsAfterOneNewLoginAndOneRepeat()
	{
		ScriptOwnerReads();
		var signedOut = Answer(HttpStatusCode.OK, "<html>requires you to login</html>");
		_handler.Script("pollview", signedOut, signedOut, signedOut);

		await Should.ThrowAsync<BggOwnerValuesSignedOutException>(() => CreateClient().ReadOwnerValuesAsync(13, 555, Token));

		_handler.Count("login").ShouldBe(2);
		_handler.Count("pollview").ShouldBe(2);
		_handler.Count("pollresults").ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "191UC6")]
	public async Task ReadOwnerValuesAsync_ResultsWithoutPollQuestions_FailsAndReturnsNothing()
	{
		ScriptOwnerReads();
		var withoutQuestions = Answer(HttpStatusCode.OK, """{"poll":{"pollid":"w1"}}""");
		_handler.Script("pollresults", withoutQuestions, withoutQuestions);

		await Should.ThrowAsync<BggOwnerValuesSignedOutException>(() => CreateClient().ReadOwnerValuesAsync(13, 555, Token));
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadOwnerValuesAsync_CollectionItemNotFound_ThrowsAReadExceptionForThatGame()
	{
		ScriptOwnerReads();
		_handler.Script("item", Json(HttpStatusCode.NotFound, "Not found"));

		await Should.ThrowAsync<BggOwnerValuesReadException>(() => CreateClient().ReadOwnerValuesAsync(13, 555, Token));

		_handler.Count("pollview").ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadOwnerValuesAsync_BggAnswers500_ThrowsAPlainWriteException()
	{
		ScriptOwnerReads();
		_handler.Script("item", Json(HttpStatusCode.InternalServerError, "Broken"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().ReadOwnerValuesAsync(13, 555, Token));

		exception.ShouldNotBeOfType<BggOwnerValuesReadException>();
		exception.Step.ShouldBe("owner values read");
	}

	[Theory]
	[Trait("AC", "193UC4")]
	[InlineData(HttpStatusCode.ServiceUnavailable)]
	[InlineData(HttpStatusCode.BadGateway)]
	[InlineData(HttpStatusCode.GatewayTimeout)]
	[InlineData(HttpStatusCode.TooManyRequests)]
	public async Task SetRatingAsync_ItemReadAnswersAnUnavailableStatus_ThrowsTheUnavailableExceptionAndWritesNothing(HttpStatusCode status)
	{
		_handler.Script("item", Answer(status, "try later"));

		var exception = await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.ShouldBeAssignableTo<BggWriteException>();
		exception.Message.ShouldContain($"failed with status {(int)status}");
		exception.Step.ShouldBe("rating");
		_handler.Count("rating").ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_ItemReadAnswers500_ThrowsAPlainWriteExceptionOfTheRatingStep()
	{
		_handler.Script("item", Json(HttpStatusCode.InternalServerError, "Broken"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.ShouldNotBeOfType<BggWriteUnavailableException>();
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_RatingWriteAnswers503_ThrowsTheUnavailableException()
	{
		_handler.Script("item", Answer(HttpStatusCode.OK, ItemBody(6)));
		_handler.Script("rating", Answer(HttpStatusCode.ServiceUnavailable, "try later"));

		await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().SetRatingAsync(555, 8m, Token));
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_TransportFails_ThrowsTheUnavailableExceptionWithTheCause()
	{
		_handler.Script("item", () => throw new HttpRequestException("connection refused"));

		var exception = await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.InnerException.ShouldBeOfType<HttpRequestException>();
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_HttpClientTimesOut_ThrowsTheUnavailableException()
	{
		_handler.Script("item", () => throw new TaskCanceledException("The request timed out."));

		await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().SetRatingAsync(555, 8m, Token));
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_CallerCancels_ThrowsTheCancellationAndNotTheUnavailableException()
	{
		using var source = new CancellationTokenSource();
		_handler.Script("item", () =>
		{
			source.Cancel();
			throw new TaskCanceledException("cancelled");
		});

		await Should.ThrowAsync<OperationCanceledException>(() => CreateClient().SetRatingAsync(555, 8m, source.Token));
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_ChallengePageWith503_ThrowsAPlainWriteException()
	{
		_handler.Script("item", Answer(HttpStatusCode.ServiceUnavailable, "<script src=\"/cdn-cgi/challenge-platform/cf-chl-bypass\"></script>"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetRatingAsync(555, 8m, Token));

		exception.GetType().ShouldBe(typeof(BggWriteException));
		exception.Message.ShouldContain("challenge");
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task ReadOwnerValuesAsync_BggAnswers503_ThrowsTheUnavailableExceptionAndNotAReadException()
	{
		ScriptOwnerReads();
		_handler.Script("item", Answer(HttpStatusCode.ServiceUnavailable, "try later"));

		var exception = await Should.ThrowAsync<BggWriteUnavailableException>(() => CreateClient().ReadOwnerValuesAsync(13, 555, Token));

		exception.ShouldNotBeOfType<BggOwnerValuesReadException>();
	}

	[Theory]
	[Trait("AC", "195UC1")]
	[InlineData(2, 68221)]
	[InlineData(10, 68227)]
	[InlineData(21, 68232)]
	public async Task SetAgeVoteAsync_AgeBggAllows_AnswersTheMinimumAgeColumnOfThatAge(int age, long column)
	{
		_handler.Script("pollview", PollView("a1"));

		await CreateClient().SetAgeVoteAsync(13, age, null, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollvote"]);
		_handler.Of("pollview").Single().Query.ShouldBe("?action=view&itempolltype=playerage&objectid=13&objecttype=thing");
		_handler.Of("pollvote").Single().Body.ShouldBe($$$"""{"pollid":"a1","action":"answer","q6930r68233":"c{{{column}}}r68233"}""");
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task SetAgeVoteAsync_NothingToKeep_PostsOnlyTheMinimumAgeAnswerWithTheWriteHeaders()
	{
		_handler.Script("pollview", PollView("a1"));

		await CreateClient().SetAgeVoteAsync(13, 10, null, Token);

		var vote = _handler.Of("pollvote").Single();
		vote.Body.ShouldNotContain("q6931");
		vote.Method.ShouldBe("POST");
		vote.ContentType.ShouldBe("application/json");
		vote.Headers["X-KL-Ajax-Request"].ShouldBe("Ajax_Request");
		vote.Headers["Origin"].ShouldBe("http://bgg.test");
		_handler.Of("pollclear").ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task SetAgeVoteAsync_WithAMaximumAgeToKeep_PostsTheMinimumAgeAnswerThenTheMaximumAgeAnswer()
	{
		_handler.Script("pollview", PollView("a1"));

		await CreateClient().SetAgeVoteAsync(13, 8, 14, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollvote", "pollvote"]);
		var votes = _handler.Of("pollvote");
		votes[0].Body.ShouldBe("""{"pollid":"a1","action":"answer","q6930r68233":"c68226r68233"}""");
		votes[1].Body.ShouldBe("""{"pollid":"a1","action":"answer","q6931r68246":"c68242r68246"}""");
	}

	[Theory]
	[Trait("AC", "195UC2")]
	[InlineData(7, null)]
	[InlineData(0, null)]
	[InlineData(22, null)]
	[InlineData(10, 7)]
	[InlineData(68227, null)]
	public async Task SetAgeVoteAsync_AgeNotOneOfTheBggAges_ThrowsBeforeAnyCall(int age, int? keep)
	{
		await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateClient().SetAgeVoteAsync(13, age, keep, Token));

		_handler.Requests.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task SetAgeVoteAsync_MaximumAgeAnswerNotStored_FailsForTheAgeVoteStep()
	{
		_handler.Script("pollview", PollView("a1"));
		_handler.Script("pollvote", Answer(HttpStatusCode.OK, """{"poll":{"pollid":"a1"}}"""), Answer(HttpStatusCode.OK, "<html>requires you to login</html>"), Answer(HttpStatusCode.OK, "<html>requires you to login</html>"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateClient().SetAgeVoteAsync(13, 8, 14, Token));

		exception.Step.ShouldBe("age vote");
		exception.Message.ShouldContain("BGG age vote was not stored");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ClearAgeVoteAsync_WithAMaximumAgeToKeep_ClearsThePollThenAnswersTheMaximumAge()
	{
		_handler.Script("pollview", PollView("a1"));

		await CreateClient().ClearAgeVoteAsync(13, 14, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollclear", "pollvote"]);
		_handler.Of("pollclear").Single().Body.ShouldBe("""{"pollid":"a1","action":"clear"}""");
		_handler.Of("pollvote").Single().Body.ShouldBe("""{"pollid":"a1","action":"answer","q6931r68246":"c68242r68246"}""");
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public async Task ClearAgeVoteAsync_NothingToKeep_PostsOnlyTheClear()
	{
		_handler.Script("pollview", PollView("a1"));

		await CreateClient().ClearAgeVoteAsync(13, null, Token);

		_handler.Requests.Select(r => r.Route).ShouldBe(["login", "pollview", "pollclear"]);
	}

	[Fact]
	[Trait("AC", "195UC2")]
	public async Task ClearAgeVoteAsync_MaximumAgeNotOneOfTheBggAges_ThrowsBeforeAnyCall()
	{
		await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateClient().ClearAgeVoteAsync(13, 7, Token));

		_handler.Requests.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ReadMaximumAgeAsync_AnswerOnTheMaximumAgeRow_ReturnsItAndIgnoresTheMinimumAge()
	{
		_handler.Script("pollview", PollView("a1"));
		_handler.Script("pollresults", PollResults("""{"results":{"answers":[{"choiceidrow":68233,"choiceidcolumn":68227},{"choiceidrow":68246,"choiceidcolumn":68242}],"question":{"choicesr":[]}}}"""));

		var maximum = await CreateClient().ReadMaximumAgeAsync(13, Token);

		maximum.ShouldBe(14);
		_handler.Of("pollview").Single().Query.ShouldBe("?action=view&itempolltype=playerage&objectid=13&objecttype=thing");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ReadMaximumAgeAsync_ResultsSignedOutTwice_Throws()
	{
		_handler.Script("pollview", PollView("a1"), PollView("a1"));
		_handler.Script("pollresults", Answer(HttpStatusCode.OK, "<html>login</html>"), Answer(HttpStatusCode.OK, "<html>login</html>"));

		await Should.ThrowAsync<BggOwnerValuesSignedOutException>(() => CreateClient().ReadMaximumAgeAsync(13, Token));

		_handler.Of("pollclear").ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task ReadAgeVotesAsync_BothAgesAnswered_ReturnsBothFromOneRead()
	{
		_handler.Script("pollview", PollView("a1"));
		_handler.Script("pollresults", PollResults("""{"results":{"answers":[{"choiceidrow":68233,"choiceidcolumn":68227},{"choiceidrow":68246,"choiceidcolumn":68242}],"question":{"choicesr":[]}}}"""));

		var (minimum, maximum) = await CreateClient().ReadAgeVotesAsync(13, Token);

		minimum.ShouldBe(10);
		maximum.ShouldBe(14);
		_handler.Of("pollresults").Count.ShouldBe(1);
	}

	private void ScriptOwnerReads(string weightAnswers = """{"choiceidrow":844150,"choiceidcolumn":844146}""")
	{
		_handler.Script("item", OwnerItem());
		_handler.Script("pollview", PollView("w1"), PollView("a1"), PollView("n1"));
		_handler.Script(
			"pollresults",
			PollResults($$$$"""{"results":{"answers":[{{{{weightAnswers}}}}],"question":{"choicesr":[]}}}"""),
			PollResults("""{"results":{"answers":[{"choiceidrow":68233,"choiceidcolumn":68227}],"question":{"choicesr":[]}}}"""),
			PollResults("""
				{"results":{"answers":[{"choiceidrow":24628,"choiceidcolumn":24621},{"choiceidrow":24629,"choiceidcolumn":24622}],
				"question":{"choicesr":[{"choiceid":24628,"choicetext":"4"},{"choiceid":24629,"choicetext":"5"}]}}}
				"""));
	}

	private static Func<HttpResponseMessage> OwnerItem() => Answer(HttpStatusCode.OK, """{"item":{"collid":555,"objectid":13,"rating":8.5}}""");

	private static Func<HttpResponseMessage> PollView(string pollId) => Answer(HttpStatusCode.OK, $$$"""{"poll":{"pollid":"{{{pollId}}}"}}""");

	private static Func<HttpResponseMessage> PollResults(string question) => Answer(HttpStatusCode.OK, $$"""{"pollquestions":[{{question}}]}""");

	private static void AssertHoldsNoSecret(string text, string[] secrets)
	{
		foreach (var secret in secrets)
		{
			text.ShouldNotContain(secret);
		}
	}

	private BggWriteHttpClient CreateClient(FakeBggHandler? handler = null)
	{
		return new BggWriteHttpClient(
			new HttpClient(handler ?? _handler) { BaseAddress = new Uri("http://bgg.test/") },
			new BggSession(),
			Options.Create(new BggSettings { Username = _username, Password = _password, BearerToken = _bearerToken }),
			_time,
			_logger);
	}

	private static Task WriteAsync(BggWriteHttpClient client, string step) =>
		step == "add"
			? client.AddToCollectionAsync(13, "Wingspan", Token)
			: client.RemoveFromCollectionAsync(555, Token);

	private static async Task WaitUntilAsync(Func<bool> condition)
	{
		for (var i = 0; i < 2000 && !condition(); i++)
		{
			await Task.Delay(1, Token);
		}

		condition().ShouldBeTrue();
	}

	private static async Task SettleAsync()
	{
		for (var i = 0; i < 50; i++)
		{
			await Task.Delay(1, Token);
		}
	}

	private async Task<T> AdvanceUntilCompleteAsync<T>(Task<T> task)
	{
		for (var i = 0; i < 2000 && !task.IsCompleted; i++)
		{
			_time.Advance(TimeSpan.FromSeconds(10));
			await Task.Delay(1, Token);
		}

		return await task;
	}
}