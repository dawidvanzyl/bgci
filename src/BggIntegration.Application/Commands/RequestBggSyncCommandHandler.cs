using BggIntegration.Application.Abstractions;
using BggIntegration.Domain.Models;
using MediatR;
using Microsoft.Extensions.Options;

namespace BggIntegration.Application.Commands;

public class RequestBggSyncCommandHandler : IRequestHandler<RequestBggSyncCommand, RequestBggSyncResult>
{
	private readonly IBggSyncQueue _queue;
	private readonly BggSettings _settings;

	public RequestBggSyncCommandHandler(IBggSyncQueue queue, IOptions<BggSettings> settings)
	{
		_queue = queue;
		_settings = settings.Value;
	}

	public async Task<RequestBggSyncResult> Handle(RequestBggSyncCommand request, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(_settings.Username))
		{
			return RequestBggSyncResult.NotConfigured;
		}

		await _queue.QueueManualSyncAsync(cancellationToken);
		return RequestBggSyncResult.Queued;
	}
}