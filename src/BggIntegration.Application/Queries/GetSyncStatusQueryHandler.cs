using BggIntegration.Application.Abstractions;
using BggIntegration.Application.DTOs;
using BggIntegration.Application.Models;
using GameCollection.Application.Queries;
using MediatR;

namespace BggIntegration.Application.Queries;

public class GetSyncStatusQueryHandler : IRequestHandler<GetSyncStatusQuery, SyncStatusDto>
{
	private readonly IBggSyncRunLog _syncLog;
	private readonly IBggRefreshRunLog _refreshLog;
	private readonly IBggRunErrorLog _errorLog;
	private readonly IBggJobSchedule _schedule;
	private readonly IMediator _mediator;

	public GetSyncStatusQueryHandler(
		IBggSyncRunLog syncLog,
		IBggRefreshRunLog refreshLog,
		IBggRunErrorLog errorLog,
		IBggJobSchedule schedule,
		IMediator mediator)
	{
		_syncLog = syncLog;
		_refreshLog = refreshLog;
		_errorLog = errorLog;
		_schedule = schedule;
		_mediator = mediator;
	}

	public async Task<SyncStatusDto> Handle(GetSyncStatusQuery request, CancellationToken cancellationToken)
	{
		var sync = await _syncLog.GetLatestAsync(cancellationToken);
		var refresh = await _refreshLog.GetLatestAsync(cancellationToken);
		var errors = await _errorLog.GetErrorsAsync(cancellationToken);
		var nextRuns = await _schedule.GetNextRunsAsync(cancellationToken);

		var failedBggIds = errors.SelectMany(error => error.FailedBggIds)
			.Concat(refresh?.FailedBggIds ?? [])
			.ToHashSet();
		var names = await GetNamesAsync(failedBggIds, cancellationToken);

		return new SyncStatusDto(
			new MembershipSyncStatusDto(sync is null ? null : ToDto(sync), nextRuns.MembershipSync),
			new RefreshStatusDto(refresh is null ? null : ToDto(refresh, names), nextRuns.Refresh),
			errors.Select(error => ToDto(error, names)).ToList(),
			errors.Count);
	}

	private async Task<IReadOnlyDictionary<int, string>> GetNamesAsync(
		IReadOnlySet<int> bggIds,
		CancellationToken cancellationToken)
	{
		if (bggIds.Count == 0)
		{
			return new Dictionary<int, string>();
		}

		var games = await _mediator.Send(new GetAllGamesQuery(), cancellationToken);
		return games
			.Where(game => game.BggId is { } bggId && bggIds.Contains(bggId))
			.DistinctBy(game => game.BggId)
			.ToDictionary(game => game.BggId!.Value, game => game.Name);
	}

	private static MembershipSyncRunDto ToDto(BggSyncRunRecord run) =>
		new(
			run.EndedAt,
			run.Result,
			BggRunMessages.For(BggRunJob.MembershipSync, run.Result, run.Failure, run.FailedBggIds.Count),
			run.Trigger == BggSyncTrigger.Manual);

	private static RefreshRunDto ToDto(BggRefreshRunRecord run, IReadOnlyDictionary<int, string> names) =>
		new(
			run.EndedAt,
			run.Result,
			BggRunMessages.For(BggRunJob.Refresh, run.Result, run.Failure, run.FailedBggIds.Count),
			run.Changed,
			run.FailedBggIds.Count,
			ToFailedGames(run.FailedBggIds, names));

	private static SyncErrorDto ToDto(BggRunErrorRecord error, IReadOnlyDictionary<int, string> names) =>
		new(
			error.EndedAt,
			error.Job,
			error.Trigger == BggSyncTrigger.Manual,
			error.Result,
			BggRunMessages.For(error.Job, error.Result, error.Failure, error.FailedBggIds.Count),
			ToFailedGames(error.FailedBggIds, names));

	private static IReadOnlyList<FailedGameDto> ToFailedGames(IReadOnlyList<int> bggIds, IReadOnlyDictionary<int, string> names) =>
		bggIds.Select(bggId => new FailedGameDto(bggId, names.GetValueOrDefault(bggId))).ToList();
}