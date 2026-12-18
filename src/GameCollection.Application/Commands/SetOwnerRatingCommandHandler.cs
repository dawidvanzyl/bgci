using GameCollection.Application.Abstractions;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class SetOwnerRatingCommandHandler : IRequestHandler<SetOwnerRatingCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public SetOwnerRatingCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(SetOwnerRatingCommand request, CancellationToken cancellationToken)
	{
		var rating = ToRating(request.Rating);
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (!game.IsBggSourced)
			throw new RatingNeedsBggGameException(request.GameId);

		var previousRating = game.OwnerValues.Rating;
		var previousRequestId = game.PendingRatingRequestId;
		var previousState = game.RatingSendState;
		var previousKnown = game.RatingKnownOnBgg;
		var requestId = Guid.NewGuid();
		game.SetOwnerRating(rating, requestId);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		try
		{
			await _bggWriteQueue.QueueRatingAsync(requestId, game.Id.Value, game.BggId!.Value, game.BggCollId, rating.Value, cancellationToken);
		}
		catch
		{
			game.RestoreOwnerRating(previousRating, previousRequestId, previousState, previousKnown);
			await _repository.UpdateOwnerValuesAsync(game, CancellationToken.None);
			throw;
		}
	}

	private static OwnerRating ToRating(decimal? value)
	{
		if (value is null)
			throw new InvalidOwnerRatingException(null);

		try
		{
			return new OwnerRating(value.Value);
		}
		catch (ArgumentOutOfRangeException)
		{
			throw new InvalidOwnerRatingException(value);
		}
	}
}