using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class SetOwnerRatingCommandHandler : IRequestHandler<SetOwnerRatingCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public SetOwnerRatingCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(SetOwnerRatingCommand request, CancellationToken cancellationToken)
	{
		var rating = ToRating(request.Rating);
		await _starter.StartAsync(
			request.GameId,
			OwnerValueKind.Rating,
			_ => false,
			(game, requestId) => game.SetOwnerRating(rating, requestId),
			(game, requestId, token) => _bggWriteQueue.QueueRatingAsync(requestId, game.Id.Value, game.BggId!.Value, game.BggCollId, rating.Value, token),
			cancellationToken);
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
