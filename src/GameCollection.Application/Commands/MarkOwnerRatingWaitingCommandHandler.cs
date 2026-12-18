using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class MarkOwnerRatingWaitingCommandHandler : IRequestHandler<MarkOwnerRatingWaitingCommand, bool>
{
	private readonly ICollectedGameRepository _repository;

	public MarkOwnerRatingWaitingCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<bool> Handle(MarkOwnerRatingWaitingCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return false;

		if (!game.MarkOwnerRatingWaiting(request.RequestId))
			return false;

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
		return true;
	}
}
