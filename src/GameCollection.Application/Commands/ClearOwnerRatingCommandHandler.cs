using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class ClearOwnerRatingCommandHandler : IRequestHandler<ClearOwnerRatingCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public ClearOwnerRatingCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public Task Handle(ClearOwnerRatingCommand request, CancellationToken cancellationToken) =>
		_starter.StartAsync(
			request.GameId,
			OwnerValueKind.Rating,
			game => game.OwnerValues.Rating is null && game.PendingRatingRequestId is null,
			(game, requestId) => game.ClearOwnerRating(requestId),
			(game, requestId, token) => _bggWriteQueue.QueueRatingAsync(requestId, game.Id.Value, game.BggId!.Value, game.BggCollId, null, token),
			cancellationToken);
}
