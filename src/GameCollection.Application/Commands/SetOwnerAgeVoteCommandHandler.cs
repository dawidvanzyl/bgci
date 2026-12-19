using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class SetOwnerAgeVoteCommandHandler : IRequestHandler<SetOwnerAgeVoteCommand>
{
	private readonly OwnerValueSendStarter _starter;
	private readonly IBggWriteQueue _bggWriteQueue;

	public SetOwnerAgeVoteCommandHandler(ICollectedGameRepository repository, IBggWriteQueue bggWriteQueue)
	{
		_starter = new OwnerValueSendStarter(repository);
		_bggWriteQueue = bggWriteQueue;
	}

	public async Task Handle(SetOwnerAgeVoteCommand request, CancellationToken cancellationToken)
	{
		var ageVote = ToAgeVote(request.AgeVote);
		await _starter.StartAsync(
			request.GameId,
			OwnerValueKind.Age,
			_ => false,
			(game, requestId) => game.SetOwnerAgeVote(ageVote, requestId),
			(game, requestId, token) => _bggWriteQueue.QueueAgeVoteAsync(requestId, game.Id.Value, game.BggId!.Value, ageVote.Value, token),
			cancellationToken);
	}

	private static OwnerAgeVote ToAgeVote(decimal? value)
	{
		if (value is null || value != decimal.Truncate(value.Value))
			throw new InvalidOwnerAgeVoteException(value);

		try
		{
			return new OwnerAgeVote((int)value.Value);
		}
		catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
		{
			throw new InvalidOwnerAgeVoteException(value);
		}
	}
}
