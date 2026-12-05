namespace Api.Responses;

public sealed record UpdateGameRefusal(string Reason)
{
	public const string BggGameReadOnly = "bgg-game-read-only";
}