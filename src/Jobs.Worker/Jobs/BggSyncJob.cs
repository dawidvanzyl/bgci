using BggIntegration.Application.Commands;
using BggIntegration.Application.Exceptions;
using BggIntegration.Application.Models;
using Hangfire.Server;
using Jobs.Application;
using Jobs.Infrastructure.Jobs;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggSyncJob : IBggSyncJob
{
	private readonly IMediator _mediator;
	private readonly IRunningJobs _runningJobs;
	private readonly IBggCallLock _bggCalls;

	public BggSyncJob(IMediator mediator, IRunningJobs runningJobs, IBggCallLock bggCalls)
	{
		_mediator = mediator;
		_runningJobs = runningJobs;
		_bggCalls = bggCalls;
	}

	public async Task RunAsync(BggSyncTrigger trigger, PerformContext? context, CancellationToken cancellationToken)
	{
		using (_runningJobs.Enter())
		using (await _bggCalls.EnterAsync(cancellationToken))
		{
			try
			{
				await _mediator.Send(new RunBggSyncCommand(trigger), cancellationToken);
			}
			catch (Exception ex) when (ex is not BggUnavailableException and not OperationCanceledException)
			{
				// A retry cannot heal this failure, and the retry policy skips this exception type
				throw new BggFinalAttemptException($"The BGG sync failed: {ex.Message}", ex);
			}
		}
	}
}