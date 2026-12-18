using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class MarkOwnerRatingFailedCommandHandler : IRequestHandler<MarkOwnerRatingFailedCommand, bool>
{
	private readonly ICollectedGameRepository _repository;

	public MarkOwnerRatingFailedCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<bool> Handle(MarkOwnerRatingFailedCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return false;

		if (!game.MarkOwnerRatingFailed(request.RequestId))
			return false;

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
		return true;
	}
}
