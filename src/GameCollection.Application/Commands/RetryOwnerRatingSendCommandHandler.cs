using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class RetryOwnerRatingSendCommandHandler : IRequestHandler<RetryOwnerRatingSendCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public RetryOwnerRatingSendCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(RetryOwnerRatingSendCommand request, CancellationToken cancellationToken)
	{
		var gameId = GameId.From(request.GameId);
		var game = await _repository.GetByIdAsync(gameId, cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (game.PendingRatingRequestId is not { } requestId)
			throw new NothingToSendException(request.GameId);

		if (game.MarkOwnerRatingRetried(requestId) is not { } earlier)
			throw new NothingToSendException(request.GameId);

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		bool requeued;
		try
		{
			requeued = await _bggWriteQueue.RetryRatingAsync(requestId, cancellationToken);
		}
		catch
		{
			await UndoAsync(gameId, requestId, earlier);
			throw;
		}

		if (!requeued)
		{
			await UndoAsync(gameId, requestId, earlier);
			throw new NothingToSendException(request.GameId);
		}
	}

	private async Task UndoAsync(GameId gameId, Guid requestId, OwnerValueSendState earlier)
	{
		var current = await _repository.GetByIdAsync(gameId, CancellationToken.None);
		if (current is not null && current.UndoOwnerRatingRetry(requestId, earlier))
			await _repository.UpdateOwnerValuesAsync(current, CancellationToken.None);
	}
}
