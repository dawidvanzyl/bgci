using GameCollection.Application.DTOs;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Queries;

public class GetGameHistoryQueryHandler : IRequestHandler<GetGameHistoryQuery, IReadOnlyList<MetricSnapshotDto>>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IMetricSnapshotRepository _snapshots;

	public GetGameHistoryQueryHandler(ICollectedGameRepository repository, IMetricSnapshotRepository snapshots)
	{
		_repository = repository;
		_snapshots = snapshots;
	}

	public async Task<IReadOnlyList<MetricSnapshotDto>> Handle(GetGameHistoryQuery request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");

		var snapshots = await _snapshots.GetByGameIdAsync(game.Id, cancellationToken);
		return snapshots
			.OrderByDescending(snapshot => snapshot.TakenAt)
			.Select(snapshot => snapshot.ToDto())
			.ToList()
			.AsReadOnly();
	}
}