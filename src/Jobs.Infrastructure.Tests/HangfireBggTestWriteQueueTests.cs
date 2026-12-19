using GameCollection.Testing.Postgres;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Jobs.Infrastructure.Jobs;
using Jobs.Infrastructure.Postgres;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Infrastructure.Tests;

public sealed class HangfireBggTestWriteQueueTests
{
	private readonly PostgresContainerFixture _postgres;
	private readonly Mock<IBackgroundJobClient> _jobs = new();

	public HangfireBggTestWriteQueueTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
		_jobs.Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns("101");
	}

	[Theory]
	[Trait("AC", "195UC3")]
	[InlineData(10)]
	[InlineData(null)]
	public async Task QueueAgeVoteAsync_VoteOrClear_InsertsOneTestAccountAgeRequestWithNoGameAndNothingCarried(int? ageVote)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var queue = new HangfireBggTestWriteQueue(database.Repository, _jobs.Object, TimeProvider.System);

		var requestId = await queue.QueueAgeVoteAsync(3179, ageVote, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Id.ShouldBe(requestId);
		request.Kind.ShouldBe("age");
		request.Account.ShouldBe("test");
		request.GameId.ShouldBeNull();
		request.AgeVote.ShouldBe(ageVote);
		request.MaximumAgeReadAt.ShouldBeNull();
		request.IdempotencyKey.ShouldBe($"test:age:{requestId}");
		var created = (Job)_jobs.Invocations.Single(i => i.Method.Name == nameof(IBackgroundJobClient.Create)).Arguments[0];
		created.Type.ShouldBe(typeof(IBggAgeVoteJob));
	}

	[Theory]
	[Trait("AC", "194UC3")]
	[InlineData(3)]
	[InlineData(null)]
	public async Task QueueWeightVoteAsync_VoteOrClear_InsertsOneTestAccountWeightRequestWithNoGame(int? weightVote)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var queue = new HangfireBggTestWriteQueue(database.Repository, _jobs.Object, TimeProvider.System);

		var requestId = await queue.QueueWeightVoteAsync(3179, weightVote, TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Id.ShouldBe(requestId);
		request.Kind.ShouldBe("weight");
		request.Account.ShouldBe("test");
		request.GameId.ShouldBeNull();
		request.WeightVote.ShouldBe(weightVote);
		request.IdempotencyKey.ShouldBe($"test:weight:{requestId}");
		var created = (Job)_jobs.Invocations.Single(i => i.Method.Name == nameof(IBackgroundJobClient.Create)).Arguments[0];
		created.Type.ShouldBe(typeof(IBggWeightVoteJob));
	}
}