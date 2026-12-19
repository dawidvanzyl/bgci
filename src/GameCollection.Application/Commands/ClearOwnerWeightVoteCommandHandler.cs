using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class ClearOwnerWeightVoteCommandHandler : IRequestHandler<ClearOwnerWeightVoteCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public ClearOwnerWeightVoteCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public Task Handle(ClearOwnerWeightVoteCommand request, CancellationToken cancellationToken) =>
		_starter.StartAsync(
			request.GameId,
			OwnerValueKind.Weight,
			game => game.OwnerValues.WeightVote is null && game.PendingWeightRequestId is null,
			(game, requestId) => game.ClearOwnerWeightVote(requestId),
			(game, requestId, token) => _bggWriteQueue.QueueWeightVoteAsync(requestId, game.Id.Value, game.BggId!.Value, null, token),
			cancellationToken);
}
