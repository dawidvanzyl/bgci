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
			Guid.NewGuid(), BggWriteKind.Remove, 13, null, string.Empty, null, "test", "remove:other", DateTimeOffset.UtcNow, null, cancellationToken);

		var ids = await Queue(database).GetPendingRemoveBggIdsAsync(cancellationToken);

		ids.ShouldBe([230802]);
	}

	private HangfireBggWriteQueue Queue(JobsTestDatabase database) =>
		new(database.Repository, _jobs.Object, TimeProvider.System, NullLogger<HangfireBggWriteQueue>.Instance);

	private (Job Job, IState State) CreatedJob()
	{
		var invocation = _jobs.Invocations.Single(i => i.Method.Name == nameof(IBackgroundJobClient.Create));
		return ((Job)invocation.Arguments[0], (IState)invocation.Arguments[1]);
	}
}