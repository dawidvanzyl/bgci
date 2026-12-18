using GameCollection.Application.DTOs;

namespace Jobs.Testing.Factories;

public static class OwnerValuesDtoFactory
{
	public static OwnerValuesDto Create(
		decimal? rating = 8.5m,
		int? weightVote = 2,
		IEnumerable<string>? bestPlayerCounts = null,
		int? ageVote = 10)
	{
		return new OwnerValuesDto(rating, weightVote, (bestPlayerCounts ?? ["4"]).ToList(), ageVote);
	}
}
