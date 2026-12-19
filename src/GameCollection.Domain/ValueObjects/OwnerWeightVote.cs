namespace GameCollection.Domain.ValueObjects;

public record OwnerWeightVote
{
	public int Value { get; }

	public OwnerWeightVote(int value)
	{
		if (value is < 1 or > 5)
		{
			throw new ArgumentOutOfRangeException(nameof(value), "My weight vote must be from 1 to 5.");
		}

		Value = value;
	}
}
