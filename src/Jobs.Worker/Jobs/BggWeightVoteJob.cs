using Hangfire.Server;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Infrastructure.Jobs;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggWeightVoteJob : IBggWeightVoteJob
{
	private readonly IMediator _mediator;
	private readonly IRunningJobs _runningJobs;

	public BggWeightVoteJob(IMediator mediator, IRunningJobs runningJobs)
	{
		_mediator = mediator;
		_runningJobs = runningJobs;
	}

	public async Task<BggWriteJobResult> RunAsync(Guid requestId, PerformContext? context, CancellationToken cancellationToken)
	{
		using (_runningJobs.Enter())
		{
			var run = await _mediator.Send(new RunBggWeightVoteCommand(requestId, RetryCount.Of(context)), cancellationToken);
			return run.Outcome switch
			{
				BggJobOutcome.WaitingForEarlierRequest => throw new WaitForEarlierRequestException(requestId),
				BggJobOutcome.WaitingForBgg => throw new WaitForBggException(requestId),
				_ => run.Result!
			};
		}
	}
}