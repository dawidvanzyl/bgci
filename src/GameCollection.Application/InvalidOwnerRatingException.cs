namespace GameCollection.Application;

public sealed class InvalidOwnerRatingException : Exception
{
	public InvalidOwnerRatingException(decimal? rating)
		: base($"The rating {rating} is not from 1 to 10 in steps of 0.5.")
	{
		Rating = rating;
	}

	public decimal? Rating { get; }
}
