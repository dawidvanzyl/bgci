using GameCollection.Application.DTOs;
using GameCollection.Domain.Policies;
using GameCollection.Domain.Repositories;
using MediatR;

namespace GameCollection.Application.Queries;

public class GetGamesDueForBggRefreshQueryHandler : IRequestHandler<GetGamesDueForBggRefreshQuery, IReadOnlyList<BggRefreshCandidateDto>>
{
	private readonly ICollectedGameRepository _repository;

	public GetGamesDueForBggRefreshQueryHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<IReadOnlyList<BggRefreshCandidateDto>> Handle(GetGamesDueForBggRefreshQuery request, CancellationToken cancellationToken)
	{
		var games = await _repository.GetAllAsync(cancellationToken);
		return BggRefreshPolicy.SelectDue(games, request.Now)
			.Select(g => new BggRefreshCandidateDto(g.Id.Value, g.BggId!.Value))
			.ToList()
			.AsReadOnly();
	}
}