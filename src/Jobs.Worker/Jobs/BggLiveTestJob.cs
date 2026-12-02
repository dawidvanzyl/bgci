using Hangfire.Server;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using MediatR;

namespace Jobs.Worker.Jobs;

public sealed class BggLiveTestJob : IBggLiveTestJob
{
	private readonly IMediator _mediator;

	public BggLiveTestJob(IMediator mediator)
	{
		_mediator = mediator;
	}

	public Task<BggLiveTestResult> RunAsync(PerformContext? context, CancellationToken cancellationToken) =>
		_mediator.Send(new RunBggLiveTestCommand(), cancellationToken);
}