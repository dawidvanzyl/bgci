namespace GameCollection.Domain.ValueObjects;

public record OwnerRating
{
	public decimal Value { get; }

	public OwnerRating(decimal value)
	{
		if (value is < 1 or > 10 || value * 2 != decimal.Truncate(value * 2))
		{
			throw new ArgumentOutOfRangeException(nameof(value), "My rating must be from 1 to 10 in steps of 0.5.");
		}

		Value = value;
	}
}
