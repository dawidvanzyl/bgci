using GameCollection.Domain.Events;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Aggregates;

public class CollectedGame
{
	private readonly List<object> _domainEvents = new();
	private readonly List<string> _categories = new();
	private readonly List<string> _mechanics = new();
	private readonly List<string> _designers = new();
	private readonly List<string> _artists = new();
	private readonly List<string> _publishers = new();
	private readonly List<string> _subdomains = new();
	private readonly List<string> _bggBestPlayerCounts = new();

	public GameId Id { get; private set; }
	public GameName Name { get; private set; }
	public int? Year { get; private set; }
	public string? Description { get; private set; }
	public PlayerCount? PlayerCount { get; private set; }
	public PlayTime? PlayTime { get; private set; }
	public int? MinPlayTimeMinutes { get; private set; }
	public int? MaxPlayTimeMinutes { get; private set; }
	public BggRating? BggRating { get; private set; }
	public BggWeight? BggWeight { get; private set; }
	public BggRatingCount? BggRatingCount { get; private set; }
	public BggRank? BggRank { get; private set; }
	public int? MinAge { get; private set; }
	public int? BestPlayerCountMin { get; private set; }
	public int? BestPlayerCountMax { get; private set; }
	public Uri? CoverImageUrl { get; private set; }
	public IReadOnlyList<string> Categories => _categories.AsReadOnly();
	public IReadOnlyList<string> Mechanics => _mechanics.AsReadOnly();
	public IReadOnlyList<string> Designers => _designers.AsReadOnly();
	public IReadOnlyList<string> Artists => _artists.AsReadOnly();
	public IReadOnlyList<string> Publishers => _publishers.AsReadOnly();
	public IReadOnlyList<string> Subdomains => _subdomains.AsReadOnly();
	public IReadOnlyList<string> BggBestPlayerCounts => _bggBestPlayerCounts.AsReadOnly();
	public int? BggCommunityAge { get; private set; }
	public BggGameId? BggId { get; private set; }
	public long? BggCollId { get; private set; }
	public BggStatus? BggStatus { get; private set; }
	public GameId? ParentGameId { get; private set; }
	public int ExpansionCount { get; private set; }
	public DateTime AddedAt { get; private set; }
	public DateTime UpdatedAt { get; private set; }
	public DateTime? LastRefreshedAt { get; private set; }
	public DateTime? LastChangedAt { get; private set; }
	public OwnerValues OwnerValues { get; private set; } = OwnerValues.None;
	public OwnerValues ImportedOwnerValues { get; private set; } = OwnerValues.None;
	public DateTime? OwnerValuesImportedAt { get; private set; }
	public Guid? PendingRatingRequestId { get; private set; }
	public OwnerValueSendState? RatingSendState { get; private set; }
	public decimal? RatingKnownOnBgg { get; private set; }

	public IReadOnlyList<object> DomainEvents => _domainEvents.AsReadOnly();

	public bool IsBggSourced => BggId is not null;

	public BggMetrics Metrics => new(BggRating, BggWeight, BggRatingCount, BggRank);

	// Private constructor for reconstitution from persistence (ORM / factory use only)
#pragma warning disable CS8618
	private CollectedGame() { }
#pragma warning restore CS8618

	public static CollectedGame Create(
		GameName name,
		int? year = null,
		string? description = null,
		PlayerCount? playerCount = null,
		PlayTime? playTime = null,
		int? minPlayTimeMinutes = null,
		int? maxPlayTimeMinutes = null,
		BggRating? bggRating = null,
		BggWeight? bggWeight = null,
		int? minAge = null,
		int? bestPlayerCountMin = null,
		int? bestPlayerCountMax = null,
		Uri? coverImageUrl = null,
		IEnumerable<string>? categories = null,
		IEnumerable<string>? mechanics = null,
		IEnumerable<string>? designers = null,
		IEnumerable<string>? artists = null,
		IEnumerable<string>? publishers = null,
		IEnumerable<string>? subdomains = null,
		BggGameId? bggId = null,
		long? bggCollId = null,
		GameId? parentGameId = null,
		BggStatus? bggStatus = null,
		BggRatingCount? bggRatingCount = null,
		BggRank? bggRank = null,
		IEnumerable<string>? bggBestPlayerCounts = null,
		int? bggCommunityAge = null)
	{
		if ((bggId is null) != (bggStatus is null))
			throw new ArgumentException("A game has a BGG status exactly when it has a BGG id.", nameof(bggStatus));

		var game = new CollectedGame
		{
			Id = GameId.New(),
			Name = name,
			Year = year,
			Description = description,
			PlayerCount = playerCount,
			PlayTime = playTime,
			MinPlayTimeMinutes = minPlayTimeMinutes,
			MaxPlayTimeMinutes = maxPlayTimeMinutes,
			BggRating = bggRating,
			BggWeight = bggWeight,
			MinAge = minAge,
			BestPlayerCountMin = bestPlayerCountMin,
			BestPlayerCountMax = bestPlayerCountMax,
			CoverImageUrl = coverImageUrl,
			BggId = bggId,
			BggCollId = bggCollId,
			BggStatus = bggStatus,
			BggRatingCount = bggRatingCount,
			BggRank = bggRank,
			BggCommunityAge = bggCommunityAge,
			ParentGameId = parentGameId,
			AddedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		};

		if (categories is not null)
			game._categories.AddRange(categories);
		if (mechanics is not null)
			game._mechanics.AddRange(mechanics);
		if (designers is not null)
			game._designers.AddRange(designers);
		if (artists is not null)
			game._artists.AddRange(artists);
		if (publishers is not null)
			game._publishers.AddRange(publishers);
		if (subdomains is not null)
			game._subdomains.AddRange(subdomains);
		if (bggBestPlayerCounts is not null)
			game._bggBestPlayerCounts.AddRange(bggBestPlayerCounts);

		game._domainEvents.Add(new GameAddedToCollection(game.Id, game.Name));
		return game;
	}

	public void UpdateDetails(
		GameName name,
		int? year,
		string? description,
		PlayerCount? playerCount,
		PlayTime? playTime,
		int? minPlayTimeMinutes,
		int? maxPlayTimeMinutes,
		BggRating? bggRating,
		BggWeight? bggWeight,
		int? minAge,
		int? bestPlayerCountMin,
		int? bestPlayerCountMax,
		Uri? coverImageUrl,
		IEnumerable<string>? categories,
		IEnumerable<string>? mechanics,
		IEnumerable<string>? designers,
		IEnumerable<string>? artists,
		IEnumerable<string>? publishers,
		IEnumerable<string>? subdomains)
	{
		Name = name;
		Year = year;
		Description = description;
		PlayerCount = playerCount;
		PlayTime = playTime;
		MinPlayTimeMinutes = minPlayTimeMinutes;
		MaxPlayTimeMinutes = maxPlayTimeMinutes;
		BggRating = bggRating;
		BggWeight = bggWeight;
		MinAge = minAge;
		BestPlayerCountMin = bestPlayerCountMin;
		BestPlayerCountMax = bestPlayerCountMax;
		CoverImageUrl = coverImageUrl;
		UpdatedAt = DateTime.UtcNow;

		_categories.Clear();
		if (categories is not null)
			_categories.AddRange(categories);

		_mechanics.Clear();
		if (mechanics is not null)
			_mechanics.AddRange(mechanics);

		_designers.Clear();
		if (designers is not null)
			_designers.AddRange(designers);

		_artists.Clear();
		if (artists is not null)
			_artists.AddRange(artists);

		_publishers.Clear();
		if (publishers is not null)
			_publishers.AddRange(publishers);

		_subdomains.Clear();
		if (subdomains is not null)
			_subdomains.AddRange(subdomains);

		_domainEvents.Add(new GameDetailsUpdated(Id, Name));
	}

	/// <summary>
	/// Applies the values BGG reports for this game. Returns <c>true</c> when a value changed.
	/// </summary>
	public bool RefreshFromBgg(
		BggRating? bggRating,
		BggWeight? bggWeight,
		int? bestPlayerCountMin,
		int? bestPlayerCountMax,
		PlayTime? playTime,
		int? minPlayTimeMinutes,
		int? maxPlayTimeMinutes,
		int? minAge,
		string? description,
		IEnumerable<string> categories,
		IEnumerable<string> mechanics,
		BggRatingCount? bggRatingCount,
		BggRank? bggRank,
		IEnumerable<string> bggBestPlayerCounts,
		int? bggCommunityAge,
		DateTime refreshedAt)
	{
		EnsureBggSourced();
		var newCategories = categories.ToList();
		var newMechanics = mechanics.ToList();
		var newBestPlayerCounts = bggBestPlayerCounts.ToList();
		var changed = BggRating != bggRating
			|| BggWeight != bggWeight
			|| BggRatingCount != bggRatingCount
			|| BggRank != bggRank
			|| BestPlayerCountMin != bestPlayerCountMin
			|| BestPlayerCountMax != bestPlayerCountMax
			|| PlayTime != playTime
			|| MinPlayTimeMinutes != minPlayTimeMinutes
			|| MaxPlayTimeMinutes != maxPlayTimeMinutes
			|| MinAge != minAge
			|| BggCommunityAge != bggCommunityAge
			|| !string.Equals(Description, description, StringComparison.Ordinal)
			|| !_categories.SequenceEqual(newCategories, StringComparer.Ordinal)
			|| !_mechanics.SequenceEqual(newMechanics, StringComparer.Ordinal)
			|| !_bggBestPlayerCounts.SequenceEqual(newBestPlayerCounts, StringComparer.Ordinal);

		if (changed)
		{
			BggRating = bggRating;
			BggWeight = bggWeight;
			BggRatingCount = bggRatingCount;
			BggRank = bggRank;
			BestPlayerCountMin = bestPlayerCountMin;
			BestPlayerCountMax = bestPlayerCountMax;
			PlayTime = playTime;
			MinPlayTimeMinutes = minPlayTimeMinutes;
			MaxPlayTimeMinutes = maxPlayTimeMinutes;
			MinAge = minAge;
			Description = description;
			_categories.Clear();
			_categories.AddRange(newCategories);
			_mechanics.Clear();
			_mechanics.AddRange(newMechanics);
			BggCommunityAge = bggCommunityAge;
			_bggBestPlayerCounts.Clear();
			_bggBestPlayerCounts.AddRange(newBestPlayerCounts);
			UpdatedAt = refreshedAt;
			LastChangedAt = refreshedAt;
			_domainEvents.Add(new GameDetailsUpdated(Id, Name));
		}

		LastRefreshedAt = refreshedAt;
		return changed;
	}

	public void ImportOwnerValues(OwnerValues fromBgg, DateTime importedAt)
	{
		EnsureBggSourced();
		if (PendingRatingRequestId is null)
		{
			OwnerValues = fromBgg;
		}
		else
		{
			OwnerValues = fromBgg.WithRating(OwnerValues.Rating);
			RatingKnownOnBgg = fromBgg.Rating;
		}

		ImportedOwnerValues = fromBgg;
		OwnerValuesImportedAt = importedAt;
	}

	public void SetOwnerRating(OwnerRating rating, Guid requestId)
	{
		EnsureBggSourced();
		StartRatingSend(rating.Value, requestId);
	}

	public void ClearOwnerRating(Guid requestId)
	{
		EnsureBggSourced();
		StartRatingSend(null, requestId);
	}

	public void RestoreOwnerRating(decimal? rating, Guid? pendingRequestId, OwnerValueSendState? sendState, decimal? knownOnBgg)
	{
		EnsureBggSourced();
		OwnerValues = OwnerValues.WithRating(rating);
		PendingRatingRequestId = pendingRequestId;
		RatingSendState = sendState;
		RatingKnownOnBgg = knownOnBgg;
	}

	public bool MarkOwnerRatingSent(Guid requestId)
	{
		if (PendingRatingRequestId != requestId)
			return false;

		ClearRatingSend();
		return true;
	}

	public bool MarkOwnerRatingFailed(Guid requestId) =>
		ChangeRatingSendState(requestId, OwnerValueSendState.Failed, OwnerValueSendState.Pending, OwnerValueSendState.WaitingForBgg);

	public bool MarkOwnerRatingWaiting(Guid requestId) =>
		ChangeRatingSendState(requestId, OwnerValueSendState.WaitingForBgg, OwnerValueSendState.Pending);

	public bool MarkOwnerRatingPending(Guid requestId) =>
		ChangeRatingSendState(requestId, OwnerValueSendState.Pending, OwnerValueSendState.WaitingForBgg);

	public OwnerValueSendState? MarkOwnerRatingRetried(Guid requestId)
	{
		if (PendingRatingRequestId != requestId || RatingSendState is null or OwnerValueSendState.Pending)
			return null;

		var earlier = RatingSendState;
		RatingSendState = OwnerValueSendState.Pending;
		return earlier;
	}

	public bool UndoOwnerRatingRetry(Guid requestId, OwnerValueSendState earlier)
	{
		if (PendingRatingRequestId != requestId || RatingSendState != OwnerValueSendState.Pending)
			return false;

		RatingSendState = earlier;
		return true;
	}

	public bool CancelOwnerRatingSend(Guid requestId)
	{
		if (PendingRatingRequestId != requestId)
			return false;

		OwnerValues = OwnerValues.WithRating(RatingKnownOnBgg);
		ClearRatingSend();
		return true;
	}

	public bool UndoOwnerRatingCancel(Guid requestId, decimal? rating, OwnerValueSendState? sendState, decimal? knownOnBgg)
	{
		if (PendingRatingRequestId is not null)
			return false;

		RestoreOwnerRating(rating, requestId, sendState, knownOnBgg);
		return true;
	}

	public bool KeepSentOwnerRating(decimal? rating)
	{
		if (PendingRatingRequestId is not null)
			return false;

		OwnerValues = OwnerValues.WithRating(rating);
		return true;
	}

	private void StartRatingSend(decimal? rating, Guid requestId)
	{
		if (PendingRatingRequestId is null)
			RatingKnownOnBgg = OwnerValues.Rating;

		OwnerValues = OwnerValues.WithRating(rating);
		PendingRatingRequestId = requestId;
		RatingSendState = OwnerValueSendState.Pending;
	}

	private void ClearRatingSend()
	{
		PendingRatingRequestId = null;
		RatingSendState = null;
		RatingKnownOnBgg = null;
	}

	private bool ChangeRatingSendState(Guid requestId, OwnerValueSendState target, params OwnerValueSendState[] allowedFrom)
	{
		if (PendingRatingRequestId != requestId || RatingSendState is not { } current || !allowedFrom.Contains(current))
			return false;

		RatingSendState = target;
		return true;
	}

	public MetricSnapshot TakeMetricSnapshot(DateTime takenAt)
	{
		EnsureBggSourced();
		return new MetricSnapshot(Id, takenAt, Metrics);
	}

	public void MarkBggSent(long bggCollId)
	{
		EnsureBggSourced();
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(bggCollId, 0);
		BggCollId = bggCollId;
		BggStatus = ValueObjects.BggStatus.Sent;
	}

	public void MarkBggFailed()
	{
		EnsureBggSourced();
		BggStatus = ValueObjects.BggStatus.Failed;
	}

	private void EnsureBggSourced()
	{
		if (!IsBggSourced)
			throw new InvalidOperationException("The game is not from BGG.");
	}

	public void ClearDomainEvents() => _domainEvents.Clear();

	// Called by the repository after reconstitution to populate the computed count.
	public void SetExpansionCount(int count) => ExpansionCount = count;

	// Factory method for reconstituting from persistence (bypasses domain logic)
	public static CollectedGame Reconstitute(
		GameId id,
		GameName name,
		int? year,
		string? description,
		PlayerCount? playerCount,
		PlayTime? playTime,
		int? minPlayTimeMinutes,
		int? maxPlayTimeMinutes,
		BggRating? bggRating,
		BggWeight? bggWeight,
		int? minAge,
		int? bestPlayerCountMin,
		int? bestPlayerCountMax,
		Uri? coverImageUrl,
		IEnumerable<string> categories,
		IEnumerable<string> mechanics,
		IEnumerable<string> designers,
		IEnumerable<string> artists,
		IEnumerable<string> publishers,
		IEnumerable<string> subdomains,
		BggGameId? bggId,
		long? bggCollId,
		BggStatus? bggStatus,
		GameId? parentGameId,
		DateTime addedAt,
		DateTime updatedAt,
		DateTime? lastRefreshedAt,
		DateTime? lastChangedAt,
		BggRatingCount? bggRatingCount,
		BggRank? bggRank,
		IEnumerable<string> bggBestPlayerCounts,
		int? bggCommunityAge,
		OwnerValues ownerValues,
		OwnerValues importedOwnerValues,
		DateTime? ownerValuesImportedAt,
		Guid? pendingRatingRequestId,
		OwnerValueSendState? ratingSendState,
		decimal? ratingKnownOnBgg)
	{
		var game = new CollectedGame
		{
			Id = id,
			Name = name,
			Year = year,
			Description = description,
			PlayerCount = playerCount,
			PlayTime = playTime,
			MinPlayTimeMinutes = minPlayTimeMinutes,
			MaxPlayTimeMinutes = maxPlayTimeMinutes,
			BggRating = bggRating,
			BggWeight = bggWeight,
			MinAge = minAge,
			BestPlayerCountMin = bestPlayerCountMin,
			BestPlayerCountMax = bestPlayerCountMax,
			CoverImageUrl = coverImageUrl,
			BggId = bggId,
			BggCollId = bggCollId,
			BggStatus = bggStatus,
			ParentGameId = parentGameId,
			AddedAt = addedAt,
			UpdatedAt = updatedAt,
			LastRefreshedAt = lastRefreshedAt,
			LastChangedAt = lastChangedAt,
			BggRatingCount = bggRatingCount,
			BggRank = bggRank,
			BggCommunityAge = bggCommunityAge,
			OwnerValues = ownerValues,
			ImportedOwnerValues = importedOwnerValues,
			OwnerValuesImportedAt = ownerValuesImportedAt,
			PendingRatingRequestId = pendingRatingRequestId,
			RatingSendState = ratingSendState,
			RatingKnownOnBgg = ratingKnownOnBgg
		};
		game._categories.AddRange(categories);
		game._mechanics.AddRange(mechanics);
		game._designers.AddRange(designers);
		game._artists.AddRange(artists);
		game._publishers.AddRange(publishers);
		game._subdomains.AddRange(subdomains);
		game._bggBestPlayerCounts.AddRange(bggBestPlayerCounts);
		return game;
	}
}