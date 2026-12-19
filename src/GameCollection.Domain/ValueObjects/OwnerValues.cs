namespace GameCollection.Domain.ValueObjects;

public record OwnerValues
{
	public static readonly IReadOnlyList<int> AgeVotes = [2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21];

	public static OwnerValues None { get; } = new(null, null, [], null);

	public decimal? Rating { get; }
	public int? WeightVote { get; }
	public IReadOnlyList<string> BestPlayerCounts { get; }
	public int? AgeVote { get; }

	public OwnerValues(decimal? rating, int? weightVote, IEnumerable<string> bestPlayerCounts, int? ageVote)
	{
		if (rating is < 1 or > 10)
		{
			throw new ArgumentOutOfRangeException(nameof(rating), "My rating must be between 1 and 10.");
		}

		if (weightVote is < 1 or > 5)
		{
			throw new ArgumentOutOfRangeException(nameof(weightVote), "My weight vote must be between 1 and 5.");
		}

		if (ageVote is { } age && !AgeVotes.Contains(age))
		{
			throw new ArgumentOutOfRangeException(nameof(ageVote), "My age vote must be one of the BGG ages.");
		}

		var counts = bestPlayerCounts.ToList();
		if (counts.Any(string.IsNullOrWhiteSpace))
		{
			throw new ArgumentException("A best player count must not be empty.", nameof(bestPlayerCounts));
		}

		Rating = rating;
		WeightVote = weightVote;
		BestPlayerCounts = counts.AsReadOnly();
		AgeVote = ageVote;
	}

	public OwnerValues WithRating(decimal? rating) => new(rating, WeightVote, BestPlayerCounts, AgeVote);

	public OwnerValues WithWeightVote(int? weightVote) => new(Rating, weightVote, BestPlayerCounts, AgeVote);

	public OwnerValues WithAgeVote(int? ageVote) => new(Rating, WeightVote, BestPlayerCounts, ageVote);

	public bool HasAny => Rating is not null || WeightVote is not null || BestPlayerCounts.Count > 0 || AgeVote is not null;
}