using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class MarkOwnerRatingPendingCommandHandler : IRequestHandler<MarkOwnerRatingPendingCommand, bool>
{
	private readonly ICollectedGameRepository _repository;

	public MarkOwnerRatingPendingCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<bool> Handle(MarkOwnerRatingPendingCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return false;

		if (!game.MarkOwnerRatingPending(request.RequestId))
			return false;

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
		return true;
	}
}
