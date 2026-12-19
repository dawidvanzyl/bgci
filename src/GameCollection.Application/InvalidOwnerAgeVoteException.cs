namespace GameCollection.Application;

public sealed class InvalidOwnerAgeVoteException : Exception
{
	public InvalidOwnerAgeVoteException(decimal? ageVote)
		: base($"The age vote {ageVote} is not one of the BGG ages.")
	{
		AgeVote = ageVote;
	}

	public decimal? AgeVote { get; }
}
