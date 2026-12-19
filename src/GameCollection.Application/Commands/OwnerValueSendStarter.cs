using GameCollection.Application.Abstractions;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Application.Commands;

internal sealed class OwnerValueSendStarter
{
	private readonly ICollectedGameRepository _repository;

	public OwnerValueSendStarter(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task StartAsync(
		Guid gameId,
		OwnerValueKind kind,
		Func<CollectedGame, bool> hasNothingToDo,
		Action<CollectedGame, Guid> apply,
		Func<CollectedGame, Guid, CancellationToken, Task> enqueue,
		CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(gameId), cancellationToken)
			?? throw new KeyNotFoundException($"Game {gameId} was not found.");
		if (!game.IsBggSourced)
			throw new OwnerValueNeedsBggGameException(gameId);

		if (hasNothingToDo(game))
			return;

		var snapshot = game.TakeSendSnapshot(kind);
		var requestId = Guid.NewGuid();
		apply(game, requestId);
		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);

		try
		{
			await enqueue(game, requestId, cancellationToken);
		}
		catch
		{
			game.RestoreSend(snapshot);
			await _repository.UpdateOwnerValuesAsync(game, CancellationToken.None);
			throw;
		}
	}
}
