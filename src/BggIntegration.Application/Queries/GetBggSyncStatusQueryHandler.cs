using BggIntegration.Application.Abstractions;
using BggIntegration.Application.DTOs;
using BggIntegration.Application.Models;
using MediatR;

namespace BggIntegration.Application.Queries;

public class GetBggSyncStatusQueryHandler : IRequestHandler<GetBggSyncStatusQuery, BggSyncStatusDto?>
{
	private const string _failedRunError = "The sync failed.";

	private readonly IBggSyncJobStates _jobStates;
	private readonly IBggSyncRunLog _log;

	public GetBggSyncStatusQueryHandler(IBggSyncJobStates jobStates, IBggSyncRunLog log)
	{
		_jobStates = jobStates;
		_log = log;
	}

	public async Task<BggSyncStatusDto?> Handle(GetBggSyncStatusQuery request, CancellationToken cancellationToken)
	{
		var active = await _jobStates.GetActiveAsync(cancellationToken);
		if (active is not null)
		{
			return new BggSyncStatusDto(active.State, active.Trigger, null, active.StartedAt, null, null);
		}

		var latest = await _log.GetLatestAsync(cancellationToken);
		return latest is null
			? null
			: new BggSyncStatusDto(
				BggSyncRunState.Ended,
				latest.Trigger,
				latest.Result,
				latest.StartedAt,
				latest.EndedAt,
				// The error of a failed run is a raw exception text, which must not reach a client
				latest.Result == BggSyncRunResult.Failed ? _failedRunError : latest.Error);
	}
}