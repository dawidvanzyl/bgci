using GameCollection.Application.Abstractions;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class CancelOwnerValueSendCommandHandler : IRequestHandler<CancelOwnerValueSendCommand>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IBggWriteQueue _bggWriteQueue;

	public CancelOwnerValueSendCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_repository = repository;
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(CancelOwnerValueSendCommand request, CancellationToken cancellationToken)
	{
		var kind = request.Kind.ToDomain();
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {request.GameId} was not found.");
		if (game.PendingRequestIdOf(kind) is not { } requestId)
			throw new NothingToSendException(request.GameId);

		var snapshot = game.TakeSendSnapshot(kind);
		game.CancelOwnerValueSend(kind, requestId);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		OwnerValueCancelOutcome outcome;
		try
		{
			outcome = await _bggWriteQueue.CancelSendAsync(request.Kind, requestId, cancellationToken);
		}
		catch
		{
			await RestoreAsync(game.Id, current => current.UndoOwnerValueCancel(requestId, snapshot));
			throw;
		}

		switch (outcome)
		{
			case OwnerValueCancelOutcome.NothingToCancel:
				await RestoreAsync(game.Id, current => current.KeepSentOwnerValue(snapshot));
				throw new NothingToSendException(request.GameId);
			case OwnerValueCancelOutcome.MaximumAgeAtRisk:
				await RestoreAsync(game.Id, current => current.UndoOwnerValueCancel(requestId, snapshot));
				throw new AgeVoteNotCancellableException(request.GameId);
		}
	}

	private async Task RestoreAsync(GameId gameId, Func<CollectedGame, bool> restore)
	{
		var current = await _repository.GetByIdAsync(gameId, CancellationToken.None);
		if (current is not null && restore(current))
			await _repository.UpdateOwnerValuesAsync(current, CancellationToken.None);
	}
}