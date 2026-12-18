using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class ClearOwnerRatingCommandHandler : IRequestHandler<ClearOwnerRatingCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public ClearOwnerRatingCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(ClearOwnerRatingCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (!game.IsBggSourced)
			throw new RatingNeedsBggGameException(request.GameId);

		if (game.OwnerValues.Rating is null && game.PendingRatingRequestId is null)
			return;

		var previousRating = game.OwnerValues.Rating;
		var previousRequestId = game.PendingRatingRequestId;
		var previousState = game.RatingSendState;
		var previousKnown = game.RatingKnownOnBgg;
		var requestId = Guid.NewGuid();
		game.ClearOwnerRating(requestId);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		try
		{
			await _bggWriteQueue.QueueRatingAsync(requestId, game.Id.Value, game.BggId!.Value, game.BggCollId, null, cancellationToken);
		}
		catch
		{
			game.RestoreOwnerRating(previousRating, previousRequestId, previousState, previousKnown);
			await _repository.UpdateOwnerValuesAsync(game, CancellationToken.None);
			throw;
		}
	}
}