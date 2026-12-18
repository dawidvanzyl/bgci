namespace GameCollection.Application;

public sealed class NothingToSendException : Exception
{
	public NothingToSendException(Guid gameId)
		: base($"Game {gameId} has no unsent rating.")
	{
		GameId = gameId;
	}

	public Guid GameId { get; }
}
