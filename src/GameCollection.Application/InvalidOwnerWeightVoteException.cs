namespace GameCollection.Application;

public sealed class InvalidOwnerWeightVoteException : Exception
{
	public InvalidOwnerWeightVoteException(decimal? weightVote)
		: base($"The weight vote {weightVote} is not a whole number from 1 to 5.")
	{
		WeightVote = weightVote;
	}

	public decimal? WeightVote { get; }
}
