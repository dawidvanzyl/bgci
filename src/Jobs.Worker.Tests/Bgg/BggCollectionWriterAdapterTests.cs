using BggIntegration.Domain.Models;
using BggIntegration.Infrastructure.Http;
using Jobs.Application;
using Jobs.Worker.Bgg;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Worker.Tests.Bgg;

public sealed class BggCollectionWriterAdapterTests
{
	private readonly Mock<IBggWriteClient> _client = new();
	private readonly FakeTimeProvider _time = new();

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task AddAsync_ClientReturnsCollId_ReturnsIt()
	{
		_client.Setup(c => c.AddToCollectionAsync(13, "Wingspan", It.IsAny<CancellationToken>())).ReturnsAsync(555);

		var collId = await CreateAdapter().AddAsync("owner", 13, "Wingspan", CancellationToken.None);

		collId.ShouldBe(555);
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task AddAsync_ClientThrows_PropagatesTheException()
	{
		_client.Setup(c => c.AddToCollectionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteException("add", "BGG add failed with status 500."));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateAdapter().AddAsync("owner", 13, "Wingspan", CancellationToken.None));

		exception.Step.ShouldBe("add");
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task AddAsync_NoCollId_Throws()
	{
		_client.Setup(c => c.AddToCollectionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);

		await Should.ThrowAsync<BggWriteException>(() => CreateAdapter().AddAsync("owner", 13, "Wingspan", CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task AddAsync_ExceedsTheTimeLimit_ThrowsAWriteException()
	{
		_client.Setup(c => c.AddToCollectionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.Returns(async (int _, string _, CancellationToken token) =>
			{
				await Task.Delay(Timeout.Infinite, token);
				return 0L;
			});

		var add = CreateAdapter().AddAsync("owner", 13, "Wingspan", CancellationToken.None);
		add.IsCompleted.ShouldBeFalse();
		_time.Advance(TimeSpan.FromSeconds(60));

		var exception = await Should.ThrowAsync<BggWriteException>(() => add);
		exception.Step.ShouldBe("add");
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task AddAsync_CallerCancels_ThrowsOperationCanceled()
	{
		using var cts = new CancellationTokenSource();
		await cts.CancelAsync();
		_client.Setup(c => c.AddToCollectionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new OperationCanceledException(cts.Token));

		await Should.ThrowAsync<OperationCanceledException>(() => CreateAdapter().AddAsync("owner", 13, "Wingspan", cts.Token));
	}

	[Theory]
	[Trait("AC", "183UC21")]
	[InlineData("", "secret", "token")]
	[InlineData("user", "", "token")]
	[InlineData("user", "secret", "")]
	public async Task AddAsync_NotConfigured_ThrowsWithoutCallingBgg(string username, string password, string bearerToken)
	{
		await Should.ThrowAsync<BggWriteException>(
			() => CreateAdapter(username, password, bearerToken).AddAsync("owner", 13, "Wingspan", CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task RemoveAsync_ClientReturns_RemovesTheItem()
	{
		await CreateAdapter().RemoveAsync("owner", 99, CancellationToken.None);

		_client.Verify(c => c.RemoveFromCollectionAsync(99, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task RemoveAsync_ClientThrows_PropagatesTheException()
	{
		_client.Setup(c => c.RemoveFromCollectionAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteException("remove", "BGG remove failed with status 500."));

		await Should.ThrowAsync<BggWriteException>(() => CreateAdapter().RemoveAsync("owner", 99, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "183UC21")]
	public async Task RemoveAsync_ExceedsTheTimeLimit_ThrowsAWriteException()
	{
		_client.Setup(c => c.RemoveFromCollectionAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.Returns((long _, CancellationToken token) => Task.Delay(Timeout.Infinite, token));

		var remove = CreateAdapter().RemoveAsync("owner", 99, CancellationToken.None);
		remove.IsCompleted.ShouldBeFalse();
		_time.Advance(TimeSpan.FromSeconds(60));

		var exception = await Should.ThrowAsync<BggWriteException>(() => remove);
		exception.Step.ShouldBe("remove");
	}

	[Theory]
	[Trait("AC", "183UC21")]
	[InlineData("", "secret")]
	[InlineData("user", "")]
	public async Task RemoveAsync_NotConfigured_ThrowsWithoutCallingBgg(string username, string password)
	{
		await Should.ThrowAsync<BggWriteException>(
			() => CreateAdapter(username, password).RemoveAsync("owner", 99, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_ClientReturns_SetsTheRatingOfTheItem()
	{
		await CreateAdapter().SetRatingAsync("owner", 99, 8.5m, CancellationToken.None);

		_client.Verify(c => c.SetRatingAsync(99, 8.5m, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task SetRatingAsync_NullRating_ClearsTheRatingOfTheItem()
	{
		await CreateAdapter().SetRatingAsync("owner", 99, null, CancellationToken.None);

		_client.Verify(c => c.SetRatingAsync(99, null, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_ExceedsTheTimeLimit_ThrowsAWriteException()
	{
		_client.Setup(c => c.SetRatingAsync(It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()))
			.Returns((long _, decimal? _, CancellationToken token) => Task.Delay(Timeout.Infinite, token));

		var rating = CreateAdapter().SetRatingAsync("owner", 99, 8m, CancellationToken.None);
		rating.IsCompleted.ShouldBeFalse();
		_time.Advance(TimeSpan.FromSeconds(60));

		(await Should.ThrowAsync<BggWriteException>(() => rating)).Step.ShouldBe("rating");
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task SetAgeVoteAsync_ClientReturns_SetsTheAgeVoteOfTheGameWithTheMaximumAgeToKeep()
	{
		await CreateAdapter().SetAgeVoteAsync("owner", 13, 10, 14, CancellationToken.None);

		_client.Verify(c => c.SetAgeVoteAsync(13, 10, 14, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ClearAgeVoteAsync_ClientReturns_ClearsTheAgePollAndKeepsTheMaximumAge()
	{
		await CreateAdapter().ClearAgeVoteAsync("owner", 13, 14, CancellationToken.None);

		_client.Verify(c => c.ClearAgeVoteAsync(13, 14, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ReadMaximumAgeAsync_ClientReturnsTheAge_ReturnsIt()
	{
		_client.Setup(c => c.ReadMaximumAgeAsync(13, It.IsAny<CancellationToken>())).ReturnsAsync(14);

		(await CreateAdapter().ReadMaximumAgeAsync("owner", 13, CancellationToken.None)).ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ReadMaximumAgeAsync_AnswerCannotBeRead_ThrowsTheUnreadableException()
	{
		_client.Setup(c => c.ReadMaximumAgeAsync(13, It.IsAny<CancellationToken>())).ThrowsAsync(new BggOwnerValuesReadException("A poll question has no results."));

		await Should.ThrowAsync<BggOwnerValuesUnreadableException>(() => CreateAdapter().ReadMaximumAgeAsync("owner", 13, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task SetAgeVoteAsync_ExceedsTheTimeLimit_ThrowsAWriteExceptionForTheAgeVoteStep()
	{
		_client.Setup(c => c.SetAgeVoteAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
			.Returns((int _, int _, int? _, CancellationToken token) => Task.Delay(Timeout.Infinite, token));

		var vote = CreateAdapter().SetAgeVoteAsync("owner", 13, 10, null, CancellationToken.None);
		vote.IsCompleted.ShouldBeFalse();
		_time.Advance(TimeSpan.FromSeconds(60));

		(await Should.ThrowAsync<BggWriteException>(() => vote)).Step.ShouldBe("age vote");
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task SetAgeVoteAndClearAgeVoteAsync_NotConfigured_ThrowWithoutCallingBgg()
	{
		await Should.ThrowAsync<BggWriteException>(() => CreateAdapter("", "secret").SetAgeVoteAsync("owner", 13, 10, null, CancellationToken.None));
		await Should.ThrowAsync<BggWriteException>(() => CreateAdapter("", "secret").ClearAgeVoteAsync("owner", 13, null, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task SetAgeVoteAsync_TestAccountLoginRejected_EndsTheJobAtOnce()
	{
		_client.Setup(c => c.SetAgeVoteAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteException("login", "BGG login failed with status 401: Invalid login"));
		var accounts = new Mock<IBggAccountClients>();
		accounts
			.Setup(a => a.Get("test"))
			.Returns(new BggAccountClient(_client.Object, new BggSettings { Username = "tester", Password = "secret", BearerToken = "token" }));

		await Should.ThrowAsync<BggFinalAttemptException>(
			() => new BggCollectionWriterAdapter(accounts.Object, _time).SetAgeVoteAsync("test", 13, 10, null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task SetAgeVoteAsync_BggUnavailable_ThrowsTheJobExceptionWithTheOriginalAsCause()
	{
		var original = new BggWriteUnavailableException("age vote", "BGG age vote failed with status 503: try later");
		_client.Setup(c => c.SetAgeVoteAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>())).ThrowsAsync(original);

		var exception = await Should.ThrowAsync<BggWriteUnavailableJobException>(
			() => CreateAdapter().SetAgeVoteAsync("owner", 13, 10, null, CancellationToken.None));

		exception.InnerException.ShouldBeSameAs(original);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task SetWeightVoteAsync_ClientReturns_SetsTheVoteOfTheGame()
	{
		await CreateAdapter().SetWeightVoteAsync("owner", 13, 3, CancellationToken.None);

		_client.Verify(c => c.SetWeightVoteAsync(13, 3, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task SetWeightVoteAsync_NullVote_ClearsTheVoteOfTheGame()
	{
		await CreateAdapter().SetWeightVoteAsync("owner", 13, null, CancellationToken.None);

		_client.Verify(c => c.SetWeightVoteAsync(13, null, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_ExceedsTheTimeLimit_ThrowsAWriteExceptionForTheWeightVoteStep()
	{
		_client.Setup(c => c.SetWeightVoteAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
			.Returns((int _, int? _, CancellationToken token) => Task.Delay(Timeout.Infinite, token));

		var vote = CreateAdapter().SetWeightVoteAsync("owner", 13, 3, CancellationToken.None);
		vote.IsCompleted.ShouldBeFalse();
		_time.Advance(TimeSpan.FromSeconds(60));

		(await Should.ThrowAsync<BggWriteException>(() => vote)).Step.ShouldBe("weight vote");
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_NotConfigured_ThrowsWithoutCallingBgg()
	{
		await Should.ThrowAsync<BggWriteException>(
			() => CreateAdapter("", "secret").SetWeightVoteAsync("owner", 13, 3, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_TestAccountLoginRejected_EndsTheJobAtOnce()
	{
		_client.Setup(c => c.SetWeightVoteAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteException("login", "BGG login failed with status 401: Invalid login"));
		var accounts = new Mock<IBggAccountClients>();
		accounts
			.Setup(a => a.Get("test"))
			.Returns(new BggAccountClient(_client.Object, new BggSettings { Username = "tester", Password = "secret", BearerToken = "token" }));

		await Should.ThrowAsync<BggFinalAttemptException>(
			() => new BggCollectionWriterAdapter(accounts.Object, _time).SetWeightVoteAsync("test", 13, 3, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task SetWeightVoteAsync_BggUnavailable_ThrowsTheJobExceptionWithTheOriginalAsCause()
	{
		var original = new BggWriteUnavailableException("weight vote", "BGG weight vote failed with status 503: try later");
		_client.Setup(c => c.SetWeightVoteAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>())).ThrowsAsync(original);

		var exception = await Should.ThrowAsync<BggWriteUnavailableJobException>(
			() => CreateAdapter().SetWeightVoteAsync("owner", 13, 3, CancellationToken.None));

		exception.InnerException.ShouldBeSameAs(original);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_NotConfigured_ThrowsWithoutCallingBgg()
	{
		await Should.ThrowAsync<BggWriteException>(
			() => CreateAdapter("", "secret").SetRatingAsync("owner", 99, 8m, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task SetRatingAsync_TestAccountLoginRejected_EndsTheJobAtOnce()
	{
		_client.Setup(c => c.SetRatingAsync(It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteException("login", "BGG login failed with status 401: Invalid login"));
		var accounts = new Mock<IBggAccountClients>();
		accounts
			.Setup(a => a.Get("test"))
			.Returns(new BggAccountClient(_client.Object, new BggSettings { Username = "tester", Password = "secret", BearerToken = "token" }));

		await Should.ThrowAsync<BggFinalAttemptException>(
			() => new BggCollectionWriterAdapter(accounts.Object, _time).SetRatingAsync("test", 99, 7.5m, CancellationToken.None));
	}

	[Theory]
	[InlineData("owner", "rating")]
	[InlineData("test", "login")]
	[Trait("AC", "193UC4")]
	public async Task SetRatingAsync_BggUnavailable_ThrowsTheJobExceptionWithTheOriginalAsCause(string account, string step)
	{
		var original = new BggWriteUnavailableException(step, $"BGG {step} failed with status 503: try later");
		_client.Setup(c => c.SetRatingAsync(It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>())).ThrowsAsync(original);
		var accounts = new Mock<IBggAccountClients>();
		accounts
			.Setup(a => a.Get(account))
			.Returns(new BggAccountClient(_client.Object, new BggSettings { Username = "tester", Password = "secret", BearerToken = "token" }));

		var exception = await Should.ThrowAsync<BggWriteUnavailableJobException>(
			() => new BggCollectionWriterAdapter(accounts.Object, _time).SetRatingAsync(account, 99, 7.5m, CancellationToken.None));

		exception.InnerException.ShouldBeSameAs(original);
		exception.Message.ShouldBe(original.Message);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task FindCollectionItemIdAsync_BggUnavailable_ThrowsTheJobExceptionWithTheOriginalAsCause()
	{
		var original = new BggWriteUnavailableException("collection item id lookup", "BGG collection item id lookup failed with status 503: try later");
		_client.Setup(c => c.FindCollectionItemIdAsync(13, It.IsAny<CancellationToken>())).ThrowsAsync(original);

		var exception = await Should.ThrowAsync<BggWriteUnavailableJobException>(
			() => CreateAdapter().FindCollectionItemIdAsync("owner", 13, CancellationToken.None));

		exception.InnerException.ShouldBeSameAs(original);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task AddAsync_BggUnavailable_KeepsTheWriteExceptionTypeForTheAddPath()
	{
		_client.Setup(c => c.AddToCollectionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteUnavailableException("add", "BGG add failed with status 503: try later"));

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateAdapter().AddAsync("owner", 13, "Wingspan", CancellationToken.None));

		exception.ShouldBeOfType<BggWriteUnavailableException>();
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_ClientFindsTheItem_ReturnsItsId()
	{
		_client.Setup(c => c.FindCollectionItemIdAsync(13, It.IsAny<CancellationToken>())).ReturnsAsync(555);

		var collId = await CreateAdapter().FindCollectionItemIdAsync("owner", 13, CancellationToken.None);

		collId.ShouldBe(555);
	}

	[Fact]
	[Trait("AC", "111UC7")]
	public async Task FindCollectionItemIdAsync_ClientFindsNothing_ReturnsNull()
	{
		_client.Setup(c => c.FindCollectionItemIdAsync(13, It.IsAny<CancellationToken>())).ReturnsAsync((long?)null);

		(await CreateAdapter().FindCollectionItemIdAsync("owner", 13, CancellationToken.None)).ShouldBeNull();
	}

	[Theory]
	[Trait("AC", "183UC21")]
	[InlineData("", "token")]
	[InlineData("user", "")]
	public async Task FindCollectionItemIdAsync_NotConfigured_ThrowsWithoutCallingBgg(string username, string bearerToken)
	{
		await Should.ThrowAsync<BggWriteException>(
			() => CreateAdapter(username, "secret", bearerToken).FindCollectionItemIdAsync("owner", 13, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadAsync_ClientReturnsValues_MapsThemToTheDto()
	{
		_client.Setup(c => c.ReadOwnerValuesAsync(13, 555, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new BggOwnerValues(8.5m, 2, ["4"], 10));

		var values = await CreateAdapter().ReadAsync(13, 555, CancellationToken.None);

		values.Rating.ShouldBe(8.5m);
		values.WeightVote.ShouldBe(2);
		values.BestPlayerCounts.ShouldBe(["4"]);
		values.AgeVote.ShouldBe(10);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadAsync_ClientThrowsAReadException_ThrowsTheUnreadableExceptionForThatGame()
	{
		var inner = new BggOwnerValuesReadException("The collection item rating is not a number.");
		_client.Setup(c => c.ReadOwnerValuesAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(inner);

		var exception = await Should.ThrowAsync<BggOwnerValuesUnreadableException>(() => CreateAdapter().ReadAsync(13, 555, CancellationToken.None));

		exception.InnerException.ShouldBeSameAs(inner);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadAsync_ClientThrowsSignedOut_PassesItThroughUnchanged()
	{
		var signedOut = new BggOwnerValuesSignedOutException("The poll answer has no poll.");
		_client.Setup(c => c.ReadOwnerValuesAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(signedOut);

		var exception = await Should.ThrowAsync<BggOwnerValuesSignedOutException>(() => CreateAdapter().ReadAsync(13, 555, CancellationToken.None));

		exception.ShouldBeSameAs(signedOut);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadAsync_ClientThrowsAPlainWriteException_PassesItThroughUnchanged()
	{
		var failure = new BggWriteException("owner values read", "BGG owner values read failed with status 500.");
		_client.Setup(c => c.ReadOwnerValuesAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(failure);

		var exception = await Should.ThrowAsync<BggWriteException>(() => CreateAdapter().ReadAsync(13, 555, CancellationToken.None));

		exception.ShouldBeSameAs(failure);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task ReadAsync_NoPasswordConfigured_ThrowsWithoutCallingBgg()
	{
		await Should.ThrowAsync<BggWriteException>(() => CreateAdapter(password: "").ReadAsync(13, 555, CancellationToken.None));

		_client.VerifyNoOtherCalls();
	}

	private BggCollectionWriterAdapter CreateAdapter(string username = "user", string password = "secret", string bearerToken = "token")
	{
		var accounts = new Mock<IBggAccountClients>();
		accounts
			.Setup(a => a.Get("owner"))
			.Returns(new BggAccountClient(
				_client.Object,
				new BggSettings { Username = username, Password = password, BearerToken = bearerToken }));
		return new BggCollectionWriterAdapter(accounts.Object, _time);
	}
}