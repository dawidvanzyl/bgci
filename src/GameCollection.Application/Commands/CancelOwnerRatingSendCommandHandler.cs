using GameCollection.Application.Abstractions;
using GameCollection.Domain.Aggregates;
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

		var rating = game.OwnerValues.Rating;
		var sendState = game.RatingSendState;
		var known = game.RatingKnownOnBgg;
		game.CancelOwnerRatingSend(requestId);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		bool cancelled;
		try
		{
			cancelled = await _bggWriteQueue.CancelRatingAsync(requestId, cancellationToken);
		}
		catch
		{
			await RestoreAsync(game.Id, current => current.UndoOwnerRatingCancel(requestId, rating, sendState, known));
			throw;
		}

		if (!cancelled)
		{
			await RestoreAsync(game.Id, current => current.KeepSentOwnerRating(rating));
			throw new NothingToSendException(request.GameId);
		}
	}

	private async Task RestoreAsync(GameId gameId, Func<CollectedGame, bool> restore)
	{
		var current = await _repository.GetByIdAsync(gameId, CancellationToken.None);
		if (current is not null && restore(current))
			await _repository.UpdateOwnerValuesAsync(current, CancellationToken.None);
	}
}