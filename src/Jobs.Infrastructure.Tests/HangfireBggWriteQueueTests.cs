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

public sealed class HangfireBggWriteQueueTests
{
	private readonly PostgresContainerFixture _postgres;
	private readonly Mock<IBackgroundJobClient> _jobs = new();

	public HangfireBggWriteQueueTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns("101");
	}

	[Fact]
	[Trait("AC", "111UC1")]
	public async Task QueueAddAsync_NewGame_InsertsOneAddRequestAndCreatesOneJobCarryingOnlyTheRequestId()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();

		await Queue(database).QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("add");
		request.BggId.ShouldBe(230802);
		request.GameId.ShouldBe(gameId);
		request.Name.ShouldBe("Azul");
		request.CollectionItemId.ShouldBeNull();
		request.Account.ShouldBe("owner");
		request.IdempotencyKey.ShouldBe($"add:{gameId}");
		request.Status.ShouldBe("queued");
		request.JobId.ShouldBe("101");
		request.Attempts.ShouldBe(0);

		var (job, state) = CreatedJob();
		job.Type.ShouldBe(typeof(IBggAddJob));
		job.Method.Name.ShouldBe(nameof(IBggAddJob.RunAsync));
		job.Args.Count.ShouldBe(3);
		job.Args[0].ShouldBe(request.Id);
		job.Args[1].ShouldBeNull();
		job.Args[2].ShouldBe(CancellationToken.None);
		state.ShouldBeOfType<EnqueuedState>().Queue.ShouldBe("bgg");
	}

	[Fact]
	[Trait("AC", "111UC2")]
	public async Task QueueRemoveAsync_GameWithCollectionItemId_InsertsOneRemoveRequestHoldingIt()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();

		await Queue(database).QueueRemoveAsync(gameId, 230802, 777, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("remove");
		request.BggId.ShouldBe(230802);
		request.GameId.ShouldBe(gameId);
		request.CollectionItemId.ShouldBe(777);
		request.IdempotencyKey.ShouldBe($"remove:{gameId}");
		request.Status.ShouldBe("queued");
		request.JobId.ShouldBe("101");

		var (job, state) = CreatedJob();
		job.Type.ShouldBe(typeof(IBggRemoveJob));
		job.Args.Count.ShouldBe(3);
		job.Args[0].ShouldBe(request.Id);
		job.Args[1].ShouldBeNull();
		state.ShouldBeOfType<EnqueuedState>().Queue.ShouldBe("bgg");
	}

	[Fact]
	[Trait("AC", "111UC2")]
	public async Task QueueRemoveAsync_GameWithoutCollectionItemId_InsertsARequestWithNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Queue(database).QueueRemoveAsync(Guid.NewGuid(), 230802, null, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).ShouldHaveSingleItem().CollectionItemId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "111UC4")]
	public async Task QueueAddAsync_JobClientThrows_LeavesNoRequestAndRethrows()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Throws(new InvalidOperationException("storage down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => Queue(database).QueueAddAsync(Guid.NewGuid(), 230802, "Azul", TestContext.Current.CancellationToken));

		(await database.RequestsAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC4")]
	public async Task QueueRemoveAsync_JobClientThrows_LeavesNoRequestAndRethrows()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Throws(new InvalidOperationException("storage down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => Queue(database).QueueRemoveAsync(Guid.NewGuid(), 230802, 777, TestContext.Current.CancellationToken));

		(await database.RequestsAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC5")]
	public async Task QueueAddAsync_SameGameTwice_CreatesOneRequestAndOneJob()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var queue = Queue(database);

		await queue.QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);
		await queue.QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).ShouldHaveSingleItem();
		_jobs.Verify(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task QueueRemoveAsync_AddWithNoAttempt_CancelsItAndCreatesNeitherARemoveRequestNorAJob()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);
		_jobs.Invocations.Clear();

		await queue.QueueRemoveAsync(gameId, 230802, null, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("add");
		request.Status.ShouldBe("cancelled");
		_jobs.Invocations.ShouldBeEmpty();
		(await database.LogAsync()).ShouldHaveSingleItem().Result.ShouldBe("cancelled by a remove");
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task QueueRemoveAsync_AddThatStartedAnAttempt_CancelsItAndQueuesTheRemove()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);
		var add = (await database.RequestsAsync()).ShouldHaveSingleItem();
		await database.Repository.StartAttemptAsync(add.Id, DateTimeOffset.UtcNow, TestContext.Current.CancellationToken);

		await queue.QueueRemoveAsync(gameId, 230802, null, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).Select(r => (r.Kind, r.Status)).ShouldBe([("add", "cancelled"), ("remove", "queued")]);
		_jobs.Verify(c => c.Create(It.Is<Job>(j => j.Type == typeof(IBggRemoveJob)), It.IsAny<IState>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task QueueRemoveAsync_AddAlreadySent_QueuesTheRemoveAndLeavesTheAddSent()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueAddAsync(gameId, 230802, "Azul", TestContext.Current.CancellationToken);
		var add = (await database.RequestsAsync()).ShouldHaveSingleItem();
		await database.Repository.CompleteAsync(
			new BggWriteCompletion(add.Id, BggWriteRequestStatus.Sent, 5, "BGG add", "owner", "{}", "added", null, 1, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow),
			TestContext.Current.CancellationToken);

		await queue.QueueRemoveAsync(gameId, 230802, 5, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).Select(r => (r.Kind, r.Status)).ShouldBe([("add", "sent"), ("remove", "queued")]);
	}

	[Fact]
	[Trait("AC", "112UC1")]
	public async Task HasUnresolvedRemoveAsync_QueuedRemoveOfTheBggId_ReturnsTrue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		await Queue(database).QueueRemoveAsync(Guid.NewGuid(), 230802, null, cancellationToken);
		await database.InsertHangfireJobAsync(101, "Enqueued");

		(await Queue(database).HasUnresolvedRemoveAsync(230802, cancellationToken)).ShouldBeTrue();
		(await Queue(database).HasUnresolvedRemoveAsync(1, cancellationToken)).ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "111UC4")]
	public async Task QueueAddAsync_RequestAbortedWhileTheJobFails_StillRemovesTheRequestRow()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		using var aborted = new CancellationTokenSource();
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()))
			.Callback(() => aborted.Cancel())
			.Throws(new InvalidOperationException("storage down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => Queue(database).QueueAddAsync(Guid.NewGuid(), 230802, "Azul", aborted.Token));

		(await database.RequestsAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC4")]
	public async Task QueueAddAsync_RecordingTheJobIdFails_DeletesTheJobAndTheRequestAndRethrows()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()))
			.Callback(() => database.ExecuteAsync("drop function set_bgg_write_request_job(uuid, text)").GetAwaiter().GetResult())
			.Returns("101");

		await Should.ThrowAsync<Exception>(
			() => Queue(database).QueueAddAsync(Guid.NewGuid(), 230802, "Azul", TestContext.Current.CancellationToken));

		(await database.RequestsAsync()).ShouldBeEmpty();
		_jobs.Verify(c => c.ChangeState("101", It.IsAny<IState>(), It.IsAny<string>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "114UC2")]
	public async Task GetPendingRemoveBggIdsAsync_QueuedRemovesOfTwoAccounts_ReturnsOnlyTheOwnerBggId()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		await Queue(database).QueueRemoveAsync(Guid.NewGuid(), 230802, null, cancellationToken);
		await database.Repository.CreateAsync(
			Guid.NewGuid(), BggWriteKind.Remove, 13, null, string.Empty, null, "test", "remove:other", DateTimeOffset.UtcNow, null, null, null, cancellationToken);

		var ids = await Queue(database).GetPendingRemoveBggIdsAsync(cancellationToken);

		ids.ShouldBe([230802]);
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task QueueRatingAsync_RatingOfAGame_InsertsOneRatingRequestWithItsOwnKeyAndCreatesOneJob()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var requestId = Guid.NewGuid();

		await Queue(database).QueueRatingAsync(requestId, gameId, 230802, 777, 8.5m, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Id.ShouldBe(requestId);
		request.Kind.ShouldBe("rating");
		request.BggId.ShouldBe(230802);
		request.GameId.ShouldBe(gameId);
		request.CollectionItemId.ShouldBe(777);
		request.Rating.ShouldBe(8.5m);
		request.Account.ShouldBe("owner");
		request.IdempotencyKey.ShouldBe($"rating:{gameId}:{requestId}");
		request.Status.ShouldBe("queued");
		request.JobId.ShouldBe("101");

		var (job, state) = CreatedJob();
		job.Type.ShouldBe(typeof(IBggRatingJob));
		job.Args[0].ShouldBe(requestId);
		state.ShouldBeOfType<EnqueuedState>().Queue.ShouldBe("bgg");
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task QueueRatingAsync_TwoSavesOfTheSameGame_KeepsTwoRequestsWithDistinctKeys()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var queue = Queue(database);

		await queue.QueueRatingAsync(Guid.NewGuid(), gameId, 230802, 777, 7m, TestContext.Current.CancellationToken);
		await queue.QueueRatingAsync(Guid.NewGuid(), gameId, 230802, 777, 8m, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).Select(r => r.IdempotencyKey).Distinct().Count().ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public async Task QueueRatingAsync_NullRating_InsertsARatingRequestWithNoValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Queue(database).QueueRatingAsync(Guid.NewGuid(), Guid.NewGuid(), 230802, null, null, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("rating");
		request.Rating.ShouldBeNull();
		request.CollectionItemId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task QueueRatingAsync_OlderQueuedAndFailedRatingsOfTheGame_CancelsBothWithOneLogRecordEachAndKeepsTheNewOneQueued()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		var queued = Guid.NewGuid();
		var failed = Guid.NewGuid();
		var other = Guid.NewGuid();
		var newest = Guid.NewGuid();
		await queue.QueueRatingAsync(failed, gameId, 230802, 777, 6m, cancellationToken);
		await database.Repository.CompleteAsync(
			new BggWriteCompletion(failed, BggWriteRequestStatus.Failed, null, "BGG rating", "owner", "{}", null, "boom", 3, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow),
			cancellationToken);
		await queue.QueueRatingAsync(other, Guid.NewGuid(), 230802, 777, 5m, cancellationToken);
		await queue.QueueRatingAsync(queued, gameId, 230802, 777, 7m, cancellationToken);

		await queue.QueueRatingAsync(newest, gameId, 230802, 777, 9m, cancellationToken);

		var rows = (await database.RequestsAsync()).ToDictionary(r => r.Id);
		rows[failed].Status.ShouldBe("cancelled");
		rows[queued].Status.ShouldBe("cancelled");
		rows[other].Status.ShouldBe("queued");
		rows[newest].Status.ShouldBe("queued");
		rows[newest].Rating.ShouldBe(9m);
		var replaced = (await database.LogAsync()).Where(l => l.Result == "replaced by a newer rating").ToList();
		replaced.Count.ShouldBe(2);
		replaced.Select(l => l.RequestId).ShouldBe([failed, queued], ignoreOrder: true);
		replaced.ShouldAllBe(l => l.JobType == "BGG rating");
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task QueueRatingAsync_JobCreationFails_LeavesTheOlderRequestQueuedAndWritesNoReplacedRecord()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var older = Guid.NewGuid();
		await Queue(database).QueueRatingAsync(older, gameId, 230802, 777, 6m, cancellationToken);
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Throws(new InvalidOperationException("storage down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => Queue(database).QueueRatingAsync(Guid.NewGuid(), gameId, 230802, 777, 9m, cancellationToken));

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("queued");
		(await database.LogAsync()).ShouldNotContain(l => l.Result == "replaced by a newer rating");
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task QueueRatingAsync_CancelFailsAfterTheEnqueue_DoesNotThrowAndKeepsTheNewRequestQueued()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var newest = Guid.NewGuid();
		await database.ExecuteAsync("drop function cancel_older_unsent_bgg_owner_value(uuid, text, timestamptz)");

		await Queue(database).QueueRatingAsync(newest, gameId, 230802, 777, 9m, cancellationToken);

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("queued");
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task QueueRatingAsync_TokenCancelledAfterTheEnqueue_StillCancelsTheOlderRequestAndDoesNotThrow()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var older = Guid.NewGuid();
		var newest = Guid.NewGuid();
		await Queue(database).QueueRatingAsync(older, gameId, 230802, 777, 6m, TestContext.Current.CancellationToken);
		await database.ExecuteAsync(
			"""
			create or replace function cancel_older_unsent_bgg_owner_value(p_request_id uuid, p_job_type text, p_at timestamptz)
			returns integer language plpgsql as $$
			begin
				perform pg_sleep(1.5);
				update bgg_write_requests set status = 'cancelled' where kind = 'rating' and id <> p_request_id and status in ('queued', 'failed');
				return 1;
			end $$
			""");
		using var source = new CancellationTokenSource();
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns(() =>
		{
			_ = Task.Delay(500).ContinueWith(_ => source.Cancel(), TaskScheduler.Default);
			return "102";
		});

		await Queue(database).QueueRatingAsync(newest, gameId, 230802, 777, 9m, source.Token);

		var rows = (await database.RequestsAsync()).ToDictionary(r => r.Id);
		rows[older].Status.ShouldBe("cancelled");
		rows[newest].Status.ShouldBe("queued");
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task QueueWeightVoteAsync_VoteOfAGame_InsertsOneWeightRequestWithItsOwnKeyAndCreatesOneJob()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var requestId = Guid.NewGuid();

		await Queue(database).QueueWeightVoteAsync(requestId, gameId, 230802, 3, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Id.ShouldBe(requestId);
		request.Kind.ShouldBe("weight");
		request.BggId.ShouldBe(230802);
		request.GameId.ShouldBe(gameId);
		request.WeightVote.ShouldBe(3);
		request.Rating.ShouldBeNull();
		request.CollectionItemId.ShouldBeNull();
		request.Account.ShouldBe("owner");
		request.IdempotencyKey.ShouldBe($"weight:{gameId}:{requestId}");
		request.Status.ShouldBe("queued");
		request.JobId.ShouldBe("101");

		var (job, state) = CreatedJob();
		job.Type.ShouldBe(typeof(IBggWeightVoteJob));
		job.Args[0].ShouldBe(requestId);
		state.ShouldBeOfType<EnqueuedState>().Queue.ShouldBe("bgg");
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task QueueWeightVoteAsync_NullVote_InsertsAWeightRequestWithNoValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Queue(database).QueueWeightVoteAsync(Guid.NewGuid(), Guid.NewGuid(), 230802, null, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Kind.ShouldBe("weight");
		request.WeightVote.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task QueueWeightVoteAsync_OlderWeightVotesAndARatingOfTheGame_CancelsOnlyTheWeightVotesWithOneLogRecordEach()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var queue = Queue(database);
		var failed = Guid.NewGuid();
		var queued = Guid.NewGuid();
		var rating = Guid.NewGuid();
		var newest = Guid.NewGuid();
		await queue.QueueWeightVoteAsync(failed, gameId, 230802, 2, cancellationToken);
		await database.Repository.CompleteAsync(
			new BggWriteCompletion(failed, BggWriteRequestStatus.Failed, null, "BGG weight vote", "owner", "{}", null, "boom", 3, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow),
			cancellationToken);
		await queue.QueueRatingAsync(rating, gameId, 230802, 777, 6m, cancellationToken);
		await queue.QueueWeightVoteAsync(queued, gameId, 230802, 3, cancellationToken);

		await queue.QueueWeightVoteAsync(newest, gameId, 230802, 5, cancellationToken);

		var rows = (await database.RequestsAsync()).ToDictionary(r => r.Id);
		rows[failed].Status.ShouldBe("cancelled");
		rows[queued].Status.ShouldBe("cancelled");
		rows[rating].Status.ShouldBe("queued");
		rows[newest].Status.ShouldBe("queued");
		var replaced = (await database.LogAsync()).Where(l => l.Result == "replaced by a newer weight vote").ToList();
		replaced.Select(l => l.RequestId).ShouldBe([failed, queued], ignoreOrder: true);
		replaced.ShouldAllBe(l => l.JobType == "BGG weight vote");
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task RetrySendAsyncAndCancelSendAsync_Weight_LogTheWeightJobType()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var retried = Guid.NewGuid();
		var cancelled = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueWeightVoteAsync(retried, Guid.NewGuid(), 230802, 3, cancellationToken);
		await FailAsync(database, retried);
		await queue.QueueWeightVoteAsync(cancelled, Guid.NewGuid(), 230802, 4, cancellationToken);

		(await queue.RetrySendAsync(OwnerValueSendKind.Weight, retried, cancellationToken)).ShouldBeTrue();
		(await queue.CancelSendAsync(OwnerValueSendKind.Weight, cancelled, cancellationToken)).ShouldBe(OwnerValueCancelOutcome.Cancelled);

		var log = (await database.LogAsync()).Where(l => l.Result is "retried by the owner" or "cancelled by the owner").ToList();
		log.Count.ShouldBe(2);
		log.ShouldAllBe(l => l.JobType == "BGG weight vote");
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task RetrySendAsyncAndCancelSendAsync_UnknownKind_Throws()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var queue = Queue(database);

		await Should.ThrowAsync<ArgumentOutOfRangeException>(
			() => queue.RetrySendAsync((OwnerValueSendKind)99, Guid.NewGuid(), TestContext.Current.CancellationToken));
		await Should.ThrowAsync<ArgumentOutOfRangeException>(
			() => queue.CancelSendAsync((OwnerValueSendKind)99, Guid.NewGuid(), TestContext.Current.CancellationToken));
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task RetryRatingAsync_FailedRequest_ReopensItWritesOneLogRecordAndRequeuesItsJobOnTheBggQueue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueRatingAsync(requestId, Guid.NewGuid(), 230802, 777, 8m, cancellationToken);
		await FailAsync(database, requestId);

		var requeued = await queue.RetrySendAsync(OwnerValueSendKind.Rating, requestId, cancellationToken);

		requeued.ShouldBeTrue();
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("queued");
		_jobs.Verify(c => c.ChangeState("101", It.Is<IState>(s => s is EnqueuedState && ((EnqueuedState)s).Queue == "bgg"), null), Times.Once);
		(await database.LogAsync()).Where(l => l.Result == "retried by the owner").ShouldHaveSingleItem().RequestId.ShouldBe(requestId);
	}

	[Theory]
	[InlineData("sent")]
	[InlineData("cancelled")]
	[Trait("AC", "193UC5")]
	public async Task RetryRatingAsync_RequestAlreadySentOrCancelled_ReturnsFalseAndChangesNothing(string status)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueRatingAsync(requestId, Guid.NewGuid(), 230802, 777, 8m, cancellationToken);
		await database.ExecuteAsync($"update bgg_write_requests set status = '{status}'");

		var requeued = await queue.RetrySendAsync(OwnerValueSendKind.Rating, requestId, cancellationToken);

		requeued.ShouldBeFalse();
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe(status);
		_jobs.Verify(c => c.ChangeState(It.IsAny<string>(), It.IsAny<IState>(), It.IsAny<string>()), Times.Never);
		(await database.LogAsync()).ShouldBeEmpty();
	}

	[Theory]
	[InlineData("queued")]
	[InlineData("failed")]
	[Trait("AC", "193UC6")]
	public async Task CancelRatingAsync_UnsentRequest_CancelsItWritesOneLogRecordAndDeletesItsJob(string status)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueRatingAsync(requestId, Guid.NewGuid(), 230802, 777, 8m, cancellationToken);
		if (status == "failed")
			await FailAsync(database, requestId);

		var cancelled = await queue.CancelSendAsync(OwnerValueSendKind.Rating, requestId, cancellationToken);

		cancelled.ShouldBe(OwnerValueCancelOutcome.Cancelled);
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("cancelled");
		_jobs.Verify(c => c.ChangeState("101", It.IsAny<IState>(), It.IsAny<string>()), Times.Once);
		var log = (await database.LogAsync()).Where(l => l.Result == "cancelled by the owner").ShouldHaveSingleItem();
		log.RequestId.ShouldBe(requestId);
		log.JobType.ShouldBe("BGG rating");
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public async Task CancelRatingAsync_RequestAlreadySent_ReturnsFalseAndChangesNothing()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		var queue = Queue(database);
		await queue.QueueRatingAsync(requestId, Guid.NewGuid(), 230802, 777, 8m, cancellationToken);
		await database.ExecuteAsync("update bgg_write_requests set status = 'sent'");

		var cancelled = await queue.CancelSendAsync(OwnerValueSendKind.Rating, requestId, cancellationToken);

		cancelled.ShouldBe(OwnerValueCancelOutcome.NothingToCancel);
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("sent");
		_jobs.Verify(c => c.ChangeState(It.IsAny<string>(), It.IsAny<IState>(), It.IsAny<string>()), Times.Never);
		(await database.LogAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "193UC3")]
	public async Task StartAttemptAsync_FailedRequest_StillCountsTheAttemptForTheSlowRetry()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var requestId = Guid.NewGuid();
		await Queue(database).QueueRatingAsync(requestId, Guid.NewGuid(), 230802, 777, 8m, cancellationToken);
		await FailAsync(database, requestId);

		var attempts = await database.Repository.StartAttemptAsync(requestId, DateTimeOffset.UtcNow, cancellationToken);

		attempts.ShouldBe(1);
	}

	private static Task FailAsync(JobsTestDatabase database, Guid requestId) =>
		database.Repository.CompleteAsync(
			new BggWriteCompletion(requestId, BggWriteRequestStatus.Failed, null, "BGG rating", "owner", "{}", null, "boom", 3, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow),
			TestContext.Current.CancellationToken);

	private HangfireBggWriteQueue Queue(JobsTestDatabase database) =>
		new(database.Repository, _jobs.Object, TimeProvider.System, NullLogger<HangfireBggWriteQueue>.Instance);

	private (Job Job, IState State) CreatedJob()
	{
		var invocation = _jobs.Invocations.Single(i => i.Method.Name == nameof(IBackgroundJobClient.Create));
		return ((Job)invocation.Arguments[0], (IState)invocation.Arguments[1]);
	}
}