using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;
using Jobs.Application;
using Jobs.Application.Commands;
using Jobs.Infrastructure.Jobs;
using Jobs.Worker.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Worker.Tests;

[Collection(GlobalJobFiltersCollection.Name)]
public sealed class OwnerValueRetryFilterTests
{
	private static readonly OwnerValueRetryPolicy _policy = new([TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(300)], TimeSpan.FromHours(6));

	private readonly Mock<IStorageConnection> _connection = new();

	[Theory]
	[InlineData(0, 60)]
	[InlineData(1, 300)]
	[InlineData(2, 21_600)]
	[InlineData(7, 21_600)]
	[Trait("AC", "193UC2")]
	public void OnStateElection_OwnerFailure_SchedulesTheGrowingThenSlowDelayAndCountsTheRetry(int retryCount, int expectedSeconds)
	{
		var filter = new OwnerValueRetryFilter(_policy);
		var context = Elect(new FailedState(new OwnerValueSendException("failed", new InvalidOperationException())), retryCount);

		filter.OnStateElection(context);

		var scheduled = context.CandidateState.ShouldBeOfType<ScheduledState>();
		scheduled.EnqueueAt.ShouldBeGreaterThan(DateTime.UtcNow.AddSeconds(expectedSeconds - 5));
		scheduled.EnqueueAt.ShouldBeLessThan(DateTime.UtcNow.AddSeconds(expectedSeconds + 5));
		_connection.Verify(c => c.SetJobParameter("1", "RetryCount", (retryCount + 1).ToString()), Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public void OnStateElection_WeightVoteOwnerFailure_SchedulesTheFirstRetryLikeAnyOwnerValue()
	{
		var filter = new OwnerValueRetryFilter(_policy);
		var context = Elect(new FailedState(new OwnerValueSendException("BGG weight vote was not stored.", new InvalidOperationException())), 0);

		filter.OnStateElection(context);

		context.CandidateState.ShouldBeOfType<ScheduledState>();
		_connection.Verify(c => c.SetJobParameter("1", "RetryCount", "1"), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public void OnStateElection_AgeVoteOwnerFailure_SchedulesTheFirstRetryLikeAnyOwnerValue()
	{
		var filter = new OwnerValueRetryFilter(_policy);
		var context = Elect(new FailedState(new OwnerValueSendException("BGG age vote was not stored.", new InvalidOperationException())), 0);

		filter.OnStateElection(context);

		context.CandidateState.ShouldBeOfType<ScheduledState>();
		_connection.Verify(c => c.SetJobParameter("1", "RetryCount", "1"), Times.Once);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public void OnStateElection_TestAccountFailureAddOrRemove_IsLeftToTheRetryPolicy()
	{
		var filter = new OwnerValueRetryFilter(_policy);
		var failures = new Exception[]
		{
			new BggFinalAttemptException("login rejected", new InvalidOperationException()),
			new BggWriteAttemptException("failed", new InvalidOperationException()),
			new InvalidOperationException("an add failed")
		};

		foreach (var exception in failures)
		{
			var failed = new FailedState(exception);
			var context = Elect(failed, 2);

			filter.OnStateElection(context);

			context.CandidateState.ShouldBeSameAs(failed);
		}

		_connection.Verify(c => c.SetJobParameter(It.IsAny<string>(), "RetryCount", It.IsAny<string>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public void OnStateElection_AnotherStateEntirely_IsLeftUnchanged()
	{
		var filter = new OwnerValueRetryFilter(_policy);
		var succeeded = new SucceededState(null, 0, 0);
		var context = Elect(succeeded, 0);

		filter.OnStateElection(context);

		context.CandidateState.ShouldBeSameAs(succeeded);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public void AddJobsWorker_RegistersOneOwnerValueFilterBetweenTheWaitFilterAndTheRetryPolicy()
	{
		new ServiceCollection().AddJobsWorker(new ConfigurationBuilder().Build());
		new ServiceCollection().AddJobsWorker(new ConfigurationBuilder().Build());
		var job = Job.FromExpression<IBggRatingJob>(j => j.RunAsync(Guid.NewGuid(), null, CancellationToken.None));

		var filters = JobFilterProviders.Providers.GetFilters(job)
			.OrderBy(f => f.Order)
			.ThenBy(f => f.Scope)
			.Select(f => f.Instance)
			.OfType<IElectStateFilter>()
			.ToList();

		filters.OfType<OwnerValueRetryFilter>().ShouldHaveSingleItem();
		var waitIndex = filters.FindIndex(f => f is WaitForEarlierRequestFilter);
		var ownerIndex = filters.FindIndex(f => f is OwnerValueRetryFilter);
		var retryIndex = filters.FindIndex(f => f is AutomaticRetryAttribute);
		waitIndex.ShouldBeLessThan(ownerIndex);
		ownerIndex.ShouldBeLessThan(retryIndex);
	}

	private ElectStateContext Elect(IState candidate, int retryCount)
	{
		_connection.Setup(c => c.GetJobParameter("1", "RetryCount")).Returns($"\"{retryCount}\"");
		var backgroundJob = new BackgroundJob("1", Job.FromExpression<IBggRatingJob>(j => j.RunAsync(Guid.NewGuid(), null, CancellationToken.None)), DateTime.UtcNow);
		var apply = new ApplyStateContext(
			new Mock<JobStorage>().Object,
			_connection.Object,
			new Mock<IWriteOnlyTransaction>().Object,
			backgroundJob,
			candidate,
			ProcessingState.StateName);
		return new ElectStateContext(apply);
	}
}