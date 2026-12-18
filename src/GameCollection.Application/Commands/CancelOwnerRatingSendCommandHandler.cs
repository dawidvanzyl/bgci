using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class CancelOwnerRatingSendCommandHandler : IRequestHandler<CancelOwnerRatingSendCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public CancelOwnerRatingSendCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(CancelOwnerRatingSendCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (game.PendingRatingRequestId is not { } requestId)
			throw new NothingToSendException(request.GameId);

		if (!await _bggWriteQueue.CancelRatingAsync(requestId, cancellationToken))
			throw new NothingToSendException(request.GameId);

		game.CancelOwnerRatingSend(requestId);
		await _repository.UpdateOwnerValuesAsync(game, CancellationToken.None);
	}
}
