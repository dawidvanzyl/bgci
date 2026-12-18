using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class ImportOwnerValuesCommandHandler : IRequestHandler<ImportOwnerValuesCommand>
{
	private readonly ICollectedGameRepository _repository;

	public ImportOwnerValuesCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task Handle(ImportOwnerValuesCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return;

		var values = request.Values;
		game.ImportOwnerValues(
			new OwnerValues(values.Rating, values.WeightVote, values.BestPlayerCounts, values.AgeVote),
			request.ImportedAt);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
	}
}
