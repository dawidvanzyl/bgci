using Hangfire.Server;
using Jobs.Application;
using Jobs.Application.Commands;
using Jobs.Infrastructure.Jobs;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggOwnerImportJob : IBggOwnerImportJob
{
	private readonly IMediator _mediator;
	private readonly IRunningJobs _runningJobs;
	private readonly IBggCallLock _bggCalls;

	public BggOwnerImportJob(IMediator mediator, IRunningJobs runningJobs, IBggCallLock bggCalls)
	{
		_mediator = mediator;
		_runningJobs = runningJobs;
		_bggCalls = bggCalls;
	}

	public async Task RunAsync(Guid gameId, PerformContext? context, CancellationToken cancellationToken)
	{
		using (_runningJobs.Enter())
		using (await _bggCalls.EnterAsync(cancellationToken))
		{
			await _mediator.Send(new RunBggOwnerImportCommand(gameId), cancellationToken);
		}
	}
}
