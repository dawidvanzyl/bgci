using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class SetOwnerWeightVoteCommandHandler : IRequestHandler<SetOwnerWeightVoteCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public SetOwnerWeightVoteCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(SetOwnerWeightVoteCommand request, CancellationToken cancellationToken)
	{
		var weightVote = ToWeightVote(request.WeightVote);
		await _starter.StartAsync(
			request.GameId,
			OwnerValueKind.Weight,
			_ => false,
			(game, requestId) => game.SetOwnerWeightVote(weightVote, requestId),
			(game, requestId, token) => _bggWriteQueue.QueueWeightVoteAsync(requestId, game.Id.Value, game.BggId!.Value, weightVote.Value, token),
			cancellationToken);
	}

	private static OwnerWeightVote ToWeightVote(decimal? value)
	{
		if (value is null || value != decimal.Truncate(value.Value))
			throw new InvalidOwnerWeightVoteException(value);

		try
		{
			return new OwnerWeightVote((int)value.Value);
		}
		catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
		{
			throw new InvalidOwnerWeightVoteException(value);
		}
	}
}
