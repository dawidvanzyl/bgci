using Hangfire.Server;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Infrastructure.Jobs;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggRemoveJob : IBggRemoveJob
{
	private readonly IMediator _mediator;
	private readonly IRunningJobs _runningJobs;

	public BggRemoveJob(IMediator mediator, IRunningJobs runningJobs)
	{
		_mediator = mediator;
		_runningJobs = runningJobs;
	}

	public async Task<BggWriteJobResult> RunAsync(Guid requestId, PerformContext? context, CancellationToken cancellationToken)
	{
		using (_runningJobs.Enter())
		{
			var run = await _mediator.Send(new RunBggRemoveCommand(requestId, RetryCount.Of(context)), cancellationToken);
			return run.Outcome == BggJobOutcome.WaitingForEarlierRequest
				? throw new WaitForEarlierRequestException(requestId)
				: run.Result!;
		}
	}
}