namespace GameCollection.Domain.ValueObjects;

public record OwnerAgeVote
{
	public int Value { get; }

	public OwnerAgeVote(int value)
	{
		if (!OwnerValues.AgeVotes.Contains(value))
		{
			throw new ArgumentOutOfRangeException(nameof(value), "My age vote must be one of the BGG ages.");
		}

		Value = value;
	}
}
