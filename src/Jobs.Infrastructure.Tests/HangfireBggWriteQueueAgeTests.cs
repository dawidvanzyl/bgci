using GameCollection.Application.Abstractions;
using GameCollection.Testing.Postgres;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Jobs.Application.Models;
using Jobs.Infrastructure.Jobs;
using Jobs.Infrastructure.Postgres;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Infrastructure.Tests;

public sealed class HangfireBggWriteQueueAgeTests
{
	private readonly PostgresContainerFixture _postgres;
	private readonly Mock<IBackgroundJobClient> _jobs = new();

	public HangfireBggWriteQueueAgeTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns("101");
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task QueueAgeVoteAsync_VoteOfAGame_InsertsOneAgeRequestWithItsOwnKeyAndCreatesOneJob()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var requestId = Guid.NewGuid();

		await Queue(database).QueueAgeVoteAsync(requestId, gameId, 230802, 10, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Id.ShouldBe(requestId);
		request.Kind.ShouldBe("age");
		request.BggId.ShouldBe(230802);
		request.GameId.ShouldBe(gameId);
		request.AgeVote.ShouldBe(10);
		request.WeightVote.ShouldBeNull();
		request.Rating.ShouldBeNull();
		request.Account.ShouldBe("owner");
		request.IdempotencyKey.ShouldBe($"age:{gameId}:{requestId}");
		request.Status.ShouldBe("queued");
		request.JobId.ShouldBe("101");

		var invocation = _jobs.Invocations.Single(i => i.Method.Name == nameof(IBackgroundJobClient.Create));
		var job = (Job)invocation.Arguments[0];
		job.Type.ShouldBe(typeof(IBggAgeVoteJob));
		job.Args[0].ShouldBe(requestId);
		((IState)invocation.Arguments[1]).ShouldBeOfType<EnqueuedState>().Queue.ShouldBe("bgg");
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public async Task QueueAgeVoteAsync_NullVote_InsertsAnAgeRequestWithNoValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Queue(database).QueueAgeVoteAsync(Guid.NewGuid(), Guid.NewGuid(), 230802, null, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("age");
		request.AgeVote.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task QueueAgeVoteAsync_OlderAgeVotesAndAWeightVoteOfTheGame_CancelsOnlyTheAgeVotesWithOneLogRecordEach()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		var failed = Guid.NewGuid();
		var queued = Guid.NewGuid();
		var weight = Guid.NewGuid();
		var newest = Guid.NewGuid();
		await queue.QueueAgeVoteAsync(failed, gameId, 230802, 8, cancellationToken);
		await FailAsync(database, failed);
		await queue.QueueWeightVoteAsync(weight, gameId, 230802, 3, cancellationToken);
		await queue.QueueAgeVoteAsync(queued, gameId, 230802, 10, cancellationToken);

		await queue.QueueAgeVoteAsync(newest, gameId, 230802, 14, cancellationToken);

		var rows = (await database.RequestsAsync()).ToDictionary(r => r.Id);
		rows[failed].Status.ShouldBe("cancelled");
		rows[queued].Status.ShouldBe("cancelled");
		rows[weight].Status.ShouldBe("queued");
		rows[newest].Status.ShouldBe("queued");
		var replaced = (await database.LogAsync()).Where(l => l.Result == "replaced by a newer age vote").ToList();
		replaced.Select(l => l.RequestId).ShouldBe([failed, queued], ignoreOrder: true);
		replaced.ShouldAllBe(l => l.JobType == "BGG age vote");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task QueueAgeVoteAsync_ReplacingAFailedClearWithARecordedMaximumAge_CarriesTheValueToTheNewRequest()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		var clear = Guid.NewGuid();
		var vote = Guid.NewGuid();
		await queue.QueueAgeVoteAsync(clear, gameId, 230802, null, cancellationToken);
		await database.Repository.RecordKeptMaximumAgeAsync(clear, 14, DateTimeOffset.UtcNow, cancellationToken);
		await FailAsync(database, clear);

		await queue.QueueAgeVoteAsync(vote, gameId, 230802, 8, cancellationToken);

		var rows = (await database.RequestsAsync()).ToDictionary(r => r.Id);
		rows[clear].Status.ShouldBe("cancelled");
		rows[vote].KeptMaximumAge.ShouldBe(14);
		rows[vote].MaximumAgeReadAt.ShouldNotBeNull();
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task RetrySendAsyncAndCancelSendAsync_Age_LogTheAgeJobType()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var retried = Guid.NewGuid();
		var cancelled = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAgeVoteAsync(retried, Guid.NewGuid(), 230802, 10, cancellationToken);
		await FailAsync(database, retried);
		await queue.QueueAgeVoteAsync(cancelled, Guid.NewGuid(), 230802, 12, cancellationToken);

		(await queue.RetrySendAsync(OwnerValueSendKind.Age, retried, cancellationToken)).ShouldBeTrue();
		(await queue.CancelSendAsync(OwnerValueSendKind.Age, cancelled, cancellationToken)).ShouldBe(OwnerValueCancelOutcome.Cancelled);

		var log = (await database.LogAsync()).Where(l => l.Result is "retried by the owner" or "cancelled by the owner").ToList();
		log.Count.ShouldBe(2);
		log.ShouldAllBe(l => l.JobType == "BGG age vote");
	}

	[Theory]
	[InlineData("queued")]
	[InlineData("failed")]
	[Trait("AC", "195UC5")]
	public async Task CancelSendAsync_AgeRequestWithARecordedMaximumAge_ReturnsMaximumAgeAtRiskAndChangesNothing(string status)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAgeVoteAsync(requestId, Guid.NewGuid(), 230802, null, cancellationToken);
		await database.Repository.RecordKeptMaximumAgeAsync(requestId, 14, DateTimeOffset.UtcNow, cancellationToken);
		if (status == "failed")
			await FailAsync(database, requestId);

		var outcome = await queue.CancelSendAsync(OwnerValueSendKind.Age, requestId, cancellationToken);

		outcome.ShouldBe(OwnerValueCancelOutcome.MaximumAgeAtRisk);
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe(status);
		_jobs.Verify(c => c.ChangeState(It.IsAny<string>(), It.IsAny<IState>(), It.IsAny<string>()), Times.Never);
		(await database.LogAsync()).ShouldNotContain(l => l.Result == "cancelled by the owner");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task CancelSendAsync_SentAgeRequest_ReturnsNothingToCancel()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAgeVoteAsync(requestId, Guid.NewGuid(), 230802, null, cancellationToken);
		await database.Repository.RecordKeptMaximumAgeAsync(requestId, 14, DateTimeOffset.UtcNow, cancellationToken);
		await database.ExecuteAsync("update bgg_write_requests set status = 'sent'");

		var outcome = await queue.CancelSendAsync(OwnerValueSendKind.Age, requestId, cancellationToken);

		outcome.ShouldBe(OwnerValueCancelOutcome.NothingToCancel);
	}

	private static Task FailAsync(JobsTestDatabase database, Guid requestId) =>
		database.Repository.CompleteAsync(
			new BggWriteCompletion(requestId, BggWriteRequestStatus.Failed, null, "BGG age vote", "owner", "{}", null, "boom", 3, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow),
			TestContext.Current.CancellationToken);

	private HangfireBggWriteQueue Queue(JobsTestDatabase database) =>
		new(database.Repository, _jobs.Object, TimeProvider.System, NullLogger<HangfireBggWriteQueue>.Instance);
}