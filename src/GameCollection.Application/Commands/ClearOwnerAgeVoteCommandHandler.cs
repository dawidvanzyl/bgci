using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class ClearOwnerAgeVoteCommandHandler : IRequestHandler<ClearOwnerAgeVoteCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public ClearOwnerAgeVoteCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public Task Handle(ClearOwnerAgeVoteCommand request, CancellationToken cancellationToken) =>
		_starter.StartAsync(
			request.GameId,
			OwnerValueKind.Age,
			game => game.OwnerValues.AgeVote is null && game.PendingAgeRequestId is null,
			(game, requestId) => game.ClearOwnerAgeVote(requestId),
			(game, requestId, token) => _bggWriteQueue.QueueAgeVoteAsync(requestId, game.Id.Value, game.BggId!.Value, null, token),
			cancellationToken);
}
