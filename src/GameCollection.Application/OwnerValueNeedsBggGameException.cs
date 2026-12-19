namespace GameCollection.Application;

public sealed class OwnerValueNeedsBggGameException : Exception
{
	public OwnerValueNeedsBggGameException(Guid gameId)
		: base($"Game {gameId} was added by hand and cannot carry a value sent to BGG.")
	{
		GameId = gameId;
	}

	public Guid GameId { get; }
}
