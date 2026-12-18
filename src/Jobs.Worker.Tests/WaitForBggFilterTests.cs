using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;
using Jobs.Infrastructure.Jobs;
using Jobs.Worker.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Worker.Tests;

[Collection(GlobalJobFiltersCollection.Name)]
public sealed class WaitForBggFilterTests
{
	private readonly Mock<IStorageConnection> _connection = new();

	[Fact]
	[Trait("AC", "193UC4")]
	public void OnStateElection_FailedWithTheWaitException_BecomesScheduledAfterTheDelay()
	{
		var filter = new WaitForBggFilter(TimeSpan.FromSeconds(7));
		var context = Elect(new FailedState(new WaitForBggException(Guid.NewGuid())));

		filter.OnStateElection(context);

		var scheduled = context.CandidateState.ShouldBeOfType<ScheduledState>();
		scheduled.EnqueueAt.ShouldBeGreaterThan(DateTime.UtcNow.AddSeconds(5));
		scheduled.EnqueueAt.ShouldBeLessThan(DateTime.UtcNow.AddSeconds(9));
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void OnStateElection_FailedWithAnotherException_StaysFailed()
	{
		var filter = new WaitForBggFilter(TimeSpan.FromSeconds(7));
		var failed = new FailedState(new InvalidOperationException("BGG down"));
		var context = Elect(failed);

		filter.OnStateElection(context);

		context.CandidateState.ShouldBeSameAs(failed);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void GlobalFilters_AFailedWaitReachesTheRetryPolicyAsScheduledAndCountsNoRetry()
	{
		new ServiceCollection().AddJobsWorker(new ConfigurationBuilder().Build());
		var job = Job.FromExpression<IBggRatingJob>(j => j.RunAsync(Guid.NewGuid(), null, CancellationToken.None));
		var filters = JobFilterProviders.Providers.GetFilters(job)
			.OrderBy(f => f.Order)
			.ThenBy(f => f.Scope)
			.Select(f => f.Instance)
			.OfType<IElectStateFilter>()
			.ToList();
		var context = Elect(new FailedState(new WaitForBggException(Guid.NewGuid())));

		foreach (var filter in filters)
		{
			filter.OnStateElection(context);
		}

		context.CandidateState.ShouldBeOfType<ScheduledState>();
		_connection.Verify(c => c.SetJobParameter(It.IsAny<string>(), "RetryCount", It.IsAny<string>()), Times.Never);
	}

	private ElectStateContext Elect(IState candidate)
	{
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
