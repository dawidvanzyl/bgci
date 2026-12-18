using BggIntegration.Application.Commands;
using BggIntegration.Application.Exceptions;
using Hangfire.Server;
using Jobs.Application;
using Jobs.Application.Commands;
using Jobs.Infrastructure.Jobs;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggRefreshJob : IBggRefreshJob
{
	private readonly IMediator _mediator;
	private readonly IRunningJobs _runningJobs;
	private readonly IBggCallLock _bggCalls;

	public BggRefreshJob(IMediator mediator, IRunningJobs runningJobs, IBggCallLock bggCalls)
	{
		_mediator = mediator;
		_runningJobs = runningJobs;
		_bggCalls = bggCalls;
	}

	public async Task RunAsync(PerformContext? context, CancellationToken cancellationToken)
	{
		using (_runningJobs.Enter())
		using (await _bggCalls.EnterAsync(cancellationToken))
		{
			try
			{
				await _mediator.Send(new RunBggOwnerImportCommand(), cancellationToken);
				await _mediator.Send(new RunBggRefreshCommand(), cancellationToken);
			}
			catch (Exception ex) when (ex is not BggUnavailableException and not OperationCanceledException)
			{
				// A retry cannot heal this failure, and the retry policy skips this exception type
				throw new BggFinalAttemptException($"The BGG refresh failed: {ex.Message}", ex);
			}
		}
	}
}