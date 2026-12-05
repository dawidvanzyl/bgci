namespace GameCollection.Application;

public sealed class BggGameReadOnlyException : Exception
{
	public BggGameReadOnlyException(Guid gameId)
		: base($"Game {gameId} comes from BGG and cannot be changed by hand.")
	{
		GameId = gameId;
	}

	public Guid GameId { get; }
}