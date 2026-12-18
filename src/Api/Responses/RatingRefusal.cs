namespace Api.Responses;

public sealed record RatingRefusal(string Reason)
{
	public const string HandGame = "rating-needs-bgg-game";
	public const string InvalidRating = "rating-not-allowed";
	public const string NothingToSend = "nothing-to-send";
}