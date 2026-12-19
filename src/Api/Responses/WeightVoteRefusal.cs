namespace Api.Responses;

public sealed record WeightVoteRefusal(string Reason)
{
	public const string HandGame = "weight-vote-needs-bgg-game";
	public const string InvalidWeightVote = "weight-vote-not-allowed";
	public const string NothingToSend = "nothing-to-send";
}
