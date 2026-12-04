using GameCollection.Application.DTOs;

namespace BggIntegration.Testing.Factories;

/// <summary>
/// Builds a <see cref="BggRefreshCandidateDto"/>, a game that is due for a refresh.
/// </summary>
public static class BggRefreshCandidateDtoFactory
{
	public static BggRefreshCandidateDto Create(int bggId = 13)
	{
		return new BggRefreshCandidateDto(Guid.NewGuid(), bggId);
	}

	/// <summary>Builds <paramref name="count"/> candidates with the BGG ids 1 to <paramref name="count"/>.</summary>
	public static BggRefreshCandidateDto[] CreateMany(int count)
	{
		return Enumerable.Range(1, count).Select(Create).ToArray();
	}
}