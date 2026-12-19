using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class RetryOwnerValueSendCommandHandler : IRequestHandler<RetryOwnerValueSendCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public RetryOwnerValueSendCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(RetryOwnerValueSendCommand request, CancellationToken cancellationToken)
	{
		var kind = request.Kind.ToDomain();
		var gameId = GameId.From(request.GameId);
		var game = await _repository.GetByIdAsync(gameId, cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (game.PendingRequestIdOf(kind) is not { } requestId)
			throw new NothingToSendException(request.GameId);

		if (game.MarkOwnerValueRetried(kind, requestId) is not { } earlier)
			throw new NothingToSendException(request.GameId);

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		bool requeued;
		try
		{
			requeued = await _bggWriteQueue.RetrySendAsync(request.Kind, requestId, cancellationToken);
		}
		catch
		{
			await UndoAsync(gameId, kind, requestId, earlier);
			throw;
		}

		if (!requeued)
		{
			await UndoAsync(gameId, kind, requestId, earlier);
			throw new NothingToSendException(request.GameId);
		}
	}

	private async Task UndoAsync(GameId gameId, OwnerValueKind kind, Guid requestId, OwnerValueSendState earlier)
	{
		var current = await _repository.GetByIdAsync(gameId, CancellationToken.None);
		if (current is not null && current.UndoOwnerValueRetry(kind, requestId, earlier))
			await _repository.UpdateOwnerValuesAsync(current, CancellationToken.None);
	}
}
