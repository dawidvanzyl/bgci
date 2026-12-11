namespace BggIntegration.Application.Models;

/// <summary>What the BGG search needs from the thing call of one game: its image and the base games it expands.</summary>
public sealed record BggSearchDetails(string? ThumbnailUrl, IReadOnlyList<int> ParentBggIds)
{
	public bool IsExpansion => ParentBggIds.Count > 0;
}
