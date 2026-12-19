using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Testing.Factories;

/// <summary>
/// Builds valid <see cref="CollectedGame"/> aggregates. Tests state only the values that matter
/// to the behaviour under test.
/// </summary>
public static class CollectedGameFactory
{
	public const int DefaultBggId = 13;
	public const long DefaultBggCollId = 99;

	public static CollectedGame CreateManual(string name = "Catan")
	{
		return CollectedGame.Create(new GameName(name));
	}

	public static CollectedGame CreateDetailed(
		string name = "Catan",
		IEnumerable<string>? categories = null,
		IEnumerable<string>? mechanics = null,
		IEnumerable<string>? designers = null,
		IEnumerable<string>? artists = null,
		IEnumerable<string>? publishers = null,
		IEnumerable<string>? subdomains = null,
		int? bggId = null,
		long? bggCollId = null,
		GameId? parentGameId = null,
		decimal? bggRating = null,
		decimal? bggWeight = null,
		int? minAge = null,
		int? minPlayers = null,
		int? maxPlayers = null,
		int? playTimeMinutes = null,
		int? minPlayTimeMinutes = null,
		int? maxPlayTimeMinutes = null,
		int? bestPlayerCountMin = null,
		int? bestPlayerCountMax = null,
		BggStatus? bggStatus = null,
		int? ratingCount = null,
		int? rank = null)
	{
		return CollectedGame.Create(
			new GameName(name),
			year: 2019,
			description: "A detailed game",
			playerCount: minPlayers is not null && maxPlayers is not null ? new PlayerCount(minPlayers.Value, maxPlayers.Value) : null,
			playTime: playTimeMinutes is not null ? new PlayTime(playTimeMinutes.Value) : null,
			minPlayTimeMinutes: minPlayTimeMinutes,
			maxPlayTimeMinutes: maxPlayTimeMinutes,
			bggRating: bggRating is not null ? new BggRating(bggRating.Value) : null,
			bggWeight: bggWeight is not null ? new BggWeight(bggWeight.Value) : null,
			minAge: minAge,
			bestPlayerCountMin: bestPlayerCountMin,
			bestPlayerCountMax: bestPlayerCountMax,
			coverImageUrl: new Uri("https://example.test/cover.png"),
			categories: categories,
			mechanics: mechanics,
			designers: designers,
			artists: artists,
			publishers: publishers,
			subdomains: subdomains,
			bggId: bggId is not null ? new BggGameId(bggId.Value) : null,
			bggCollId: bggCollId,
			parentGameId: parentGameId,
			bggStatus: bggId is not null ? bggStatus ?? BggStatus.Sent : null,
			bggRatingCount: ratingCount is not null ? new BggRatingCount(ratingCount.Value) : null,
			bggRank: rank is not null ? new BggRank(rank.Value) : null);
	}

	/// <summary>A stored game from BGG with a value in every field that a refresh reads.</summary>
	public static CollectedGame CreateStoredBgg(
		string name = "Catan",
		int bggId = DefaultBggId,
		int? year = 2019,
		DateTime? lastRefreshedAt = null,
		GameId? parentGameId = null,
		DateTime? addedAt = null,
		int? ratingCount = null,
		int? rank = null,
		DateTime? lastChangedAt = null,
		IEnumerable<string>? bestPlayerCounts = null,
		int? communityAge = null,
		OwnerValues? ownerValues = null,
		DateTime? ownerValuesImportedAt = null,
		Guid? pendingRatingRequestId = null,
		OwnerValueSendState? ratingSendState = null,
		decimal? ratingKnownOnBgg = null,
		Guid? pendingWeightRequestId = null,
		OwnerValueSendState? weightSendState = null,
		int? weightKnownOnBgg = null,
		Guid? pendingAgeRequestId = null,
		OwnerValueSendState? ageSendState = null,
		int? ageKnownOnBgg = null)
	{
		var added = addedAt ?? new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
		return CollectedGame.Reconstitute(
			id: GameId.New(),
			name: new GameName(name),
			year: year,
			description: "Trade and build.",
			playerCount: new PlayerCount(3, 4),
			playTime: new PlayTime(90),
			minPlayTimeMinutes: 60,
			maxPlayTimeMinutes: 120,
			bggRating: new BggRating(7.1m),
			bggWeight: new BggWeight(2.3m),
			minAge: 10,
			bestPlayerCountMin: 3,
			bestPlayerCountMax: 4,
			coverImageUrl: new Uri("https://example.test/cover.png"),
			categories: ["Negotiation"],
			mechanics: ["Dice Rolling", "Trading"],
			designers: ["Klaus Teuber"],
			artists: [],
			publishers: [],
			subdomains: [],
			bggId: new BggGameId(bggId),
			bggCollId: DefaultBggCollId,
			bggStatus: BggStatus.Sent,
			parentGameId: parentGameId,
			addedAt: added,
			updatedAt: added,
			lastRefreshedAt: lastRefreshedAt,
			lastChangedAt: lastChangedAt,
			bggRatingCount: ratingCount is not null ? new BggRatingCount(ratingCount.Value) : null,
			bggRank: rank is not null ? new BggRank(rank.Value) : null,
			bggBestPlayerCounts: bestPlayerCounts ?? [],
			bggCommunityAge: communityAge,
			ownerValues: ownerValues ?? OwnerValues.None,
			importedOwnerValues: ownerValues ?? OwnerValues.None,
			ownerValuesImportedAt: ownerValuesImportedAt,
			pendingRatingRequestId: pendingRatingRequestId,
			ratingSendState: pendingRatingRequestId is null ? null : ratingSendState ?? OwnerValueSendState.Pending,
			ratingKnownOnBgg: ratingKnownOnBgg,
			pendingWeightRequestId: pendingWeightRequestId,
			weightSendState: pendingWeightRequestId is null ? null : weightSendState ?? OwnerValueSendState.Pending,
			weightKnownOnBgg: weightKnownOnBgg,
			pendingAgeRequestId: pendingAgeRequestId,
			ageSendState: pendingAgeRequestId is null ? null : ageSendState ?? OwnerValueSendState.Pending,
			ageKnownOnBgg: ageKnownOnBgg);
	}

	public static CollectedGame CreateFromBgg(
		string name = "Catan",
		int bggId = DefaultBggId,
		long? bggCollId = DefaultBggCollId,
		BggStatus bggStatus = BggStatus.Sent)
	{
		return CollectedGame.Create(
			new GameName(name),
			bggId: new BggGameId(bggId),
			bggCollId: bggCollId,
			bggStatus: bggStatus);
	}
}