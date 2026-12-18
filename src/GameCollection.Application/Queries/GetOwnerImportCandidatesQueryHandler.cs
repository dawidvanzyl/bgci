using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Policies;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Queries;

public class GetOwnerImportCandidatesQueryHandler : IRequestHandler<GetOwnerImportCandidatesQuery, IReadOnlyList<OwnerImportCandidateDto>>
{
	private readonly ICollectedGameRepository _repository;

	public GetOwnerImportCandidatesQueryHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<IReadOnlyList<OwnerImportCandidateDto>> Handle(GetOwnerImportCandidatesQuery request, CancellationToken cancellationToken)
	{
		IReadOnlyList<CollectedGame> games;
		if (request.GameId is { } gameId)
		{
			var game = await _repository.GetByIdAsync(GameId.From(gameId), cancellationToken);
			games = game is not null && OwnerImportPolicy.CanImport(game) ? [game] : [];
		}
		else
		{
			games = OwnerImportPolicy.SelectDue(await _repository.GetAllAsync(cancellationToken), request.Now);
		}

		return games
			.Select(g => new OwnerImportCandidateDto(g.Id.Value, g.BggId!.Value, g.BggCollId!.Value))
			.ToList()
			.AsReadOnly();
	}
}
