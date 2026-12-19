using BggIntegration.Domain.Models;

namespace BggIntegration.Infrastructure.Http;

public interface IBggWriteClient
{
	Task<long> AddToCollectionAsync(int bggId, string name, CancellationToken cancellationToken = default);

	Task RemoveFromCollectionAsync(long collId, CancellationToken cancellationToken = default);

	/// <summary>Sets my rating on a collection item, or clears it when <paramref name="rating"/> is null. BGG stores a value it should refuse, so a rating other than 1 to 10 in steps of 0.5 throws before any call.</summary>
	Task SetRatingAsync(long collId, decimal? rating, CancellationToken cancellationToken = default);

	/// <summary>Reads my rating of a collection item. It is null when there is none.</summary>
	Task<decimal?> ReadRatingAsync(long collId, CancellationToken cancellationToken = default);

	/// <summary>Sets my weight vote on a game, or clears my votes in its weight poll when <paramref name="weightVote"/> is null. BGG stores an unknown column id, so a vote other than 1 to 5 throws before any call. It needs no collection item.</summary>
	Task SetWeightVoteAsync(int bggId, int? weightVote, CancellationToken cancellationToken = default);

	/// <summary>Reads my weight vote on a game. It is null when there is none.</summary>
	Task<int?> ReadWeightVoteAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Sets my minimum age vote on a game. With <paramref name="keepMaximumAge"/> it then answers the maximum age question again. An age that BGG has no column for throws before any call.</summary>
	Task SetAgeVoteAsync(int bggId, int ageVote, int? keepMaximumAge, CancellationToken cancellationToken = default);

	/// <summary>Reads my maximum age vote on a game. It is null when there is none. A clear of the age poll removes it, so it is read first.</summary>
	Task<int?> ReadMaximumAgeAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Clears my votes in the age poll of a game, which removes both ages, and then answers the maximum age question again when <paramref name="keepMaximumAge"/> has a value.</summary>
	Task ClearAgeVoteAsync(int bggId, int? keepMaximumAge, CancellationToken cancellationToken = default);

	/// <summary>Reads my minimum and maximum age votes on a game. Each is null when there is none.</summary>
	Task<(int? Minimum, int? Maximum)> ReadAgeVotesAsync(int bggId, CancellationToken cancellationToken = default);

	Task<long?> FindCollectionItemIdAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Reads my rating and my three poll votes for one game. Either every value is returned or the call throws.</summary>
	Task<BggOwnerValues> ReadOwnerValuesAsync(int bggId, long collId, CancellationToken cancellationToken = default);
}