namespace Api.Responses;

public sealed record AgeVoteRefusal(string Reason)
{
	public const string HandGame = "age-vote-needs-bgg-game";
	public const string InvalidAgeVote = "age-vote-not-allowed";
	public const string NothingToSend = "nothing-to-send";
	public const string ClearReachedBgg = "age-clear-reached-bgg";
}
