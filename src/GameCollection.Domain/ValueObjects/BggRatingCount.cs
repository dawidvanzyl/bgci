namespace GameCollection.Domain.ValueObjects;

public record BggRatingCount
{
	public int Value { get; }

	public BggRatingCount(int value)
	{
		if (value < 0)
		{
			throw new ArgumentException("BGG rating count must be zero or more.", nameof(value));
		}

		Value = value;
	}
}