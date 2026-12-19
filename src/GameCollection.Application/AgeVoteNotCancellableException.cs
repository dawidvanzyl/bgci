namespace GameCollection.Application;

public sealed class AgeVoteNotCancellableException : Exception
{
	public AgeVoteNotCancellableException(Guid gameId)
		: base($"The age send of game {gameId} cannot be cancelled because BGG may have lost its maximum age.")
	{
		GameId = gameId;
	}

	public Guid GameId { get; }
}
