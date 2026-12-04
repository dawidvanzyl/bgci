namespace GameCollection.Domain.ValueObjects;

public record BggRank
{
	public int Value { get; }

	public BggRank(int value)
	{
		if (value < 1)
		{
			throw new ArgumentException("BGG rank must be 1 or more.", nameof(value));
		}

		Value = value;
	}
}