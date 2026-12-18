using GameCollection.Application.DTOs;

namespace Jobs.Application.Abstractions;

/// <summary>
/// Port that reads my rating and my poll votes for one game from the BGG account of the owner.
/// Throws <see cref="BggOwnerValuesUnreadableException"/> for a bad answer of that one game, and any other exception when the whole read fails.
/// </summary>
public interface IBggOwnerValuesReader
{
	Task<OwnerValuesDto> ReadAsync(int bggId, long collectionItemId, CancellationToken cancellationToken = default);
}
