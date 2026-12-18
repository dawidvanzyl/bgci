namespace GameCollection.Application;

public sealed class RatingNeedsBggGameException : Exception
{
	public RatingNeedsBggGameException(Guid gameId)
		: base($"Game {gameId} was added by hand and cannot carry a BGG rating.")
	{
		GameId = gameId;
	}

	public Guid GameId { get; }
}
