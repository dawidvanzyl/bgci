using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;
using GameCollection.Infrastructure.Postgres;
using GameCollection.Infrastructure.Tests.Postgres.Migrations;
using GameCollection.Testing.Factories;
using GameCollection.Testing.Postgres;
using Shared.Persistence.Migrations;
using Shouldly;
using Xunit;

namespace GameCollection.Infrastructure.Tests.Postgres;

public sealed class PostgresCollectedGameRepositoryTests
{
	private static readonly TimeSpan _timestampTolerance = TimeSpan.FromMilliseconds(1);

	private readonly PostgresContainerFixture _postgres;

	public PostgresCollectedGameRepositoryTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
	}

	[Fact]
	[Trait("AC", "64UC1")]
	public async Task GetByIdAsync_GameWithLists_ReturnsEachListInOrder()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateDetailed(
			categories: ["Zeta", "Alpha", "Mu"],
			mechanics: ["Dice", "Auction"],
			designers: ["Yves", "Anna", "Mark"],
			artists: ["Zoe"],
			publishers: ["Tau", "Pi"],
			subdomains: ["Strategy", "Family"]);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.Categories.ShouldBe(["Zeta", "Alpha", "Mu"]);
		stored.Mechanics.ShouldBe(["Dice", "Auction"]);
		stored.Designers.ShouldBe(["Yves", "Anna", "Mark"]);
		stored.Artists.ShouldBe(["Zoe"]);
		stored.Publishers.ShouldBe(["Tau", "Pi"]);
		stored.Subdomains.ShouldBe(["Strategy", "Family"]);
	}

	[Fact]
	[Trait("AC", "64UC1")]
	public async Task GetByIdAsync_GameWithEmptyLists_ReturnsEmptyLists()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateDetailed(categories: ["Alpha"]);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.Mechanics.ShouldBeEmpty();
		stored.Designers.ShouldBeEmpty();
		stored.Artists.ShouldBeEmpty();
		stored.Publishers.ShouldBeEmpty();
		stored.Subdomains.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "64UC1")]
	public async Task GetByIdAsync_GameWithEveryOptionalValueNull_ReturnsGameWithNulls()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateManual("Bare");
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.Name.Value.ShouldBe("Bare");
		stored.Year.ShouldBeNull();
		stored.PlayerCount.ShouldBeNull();
		stored.BggRating.ShouldBeNull();
		stored.BggId.ShouldBeNull();
		stored.BggCollId.ShouldBeNull();
		stored.ParentGameId.ShouldBeNull();
		stored.CoverImageUrl.ShouldBeNull();
		stored.Categories.ShouldBeEmpty();
		stored.AddedAt.ShouldBe(game.AddedAt, _timestampTolerance);
		stored.UpdatedAt.ShouldBe(game.UpdatedAt, _timestampTolerance);
	}

	[Fact]
	[Trait("AC", "64UC2")]
	public async Task GetByIdAsync_ValuesWithSeparatorCharacters_ReturnsEachValueUnchanged()
	{
		var repository = await NewRepositoryAsync();
		string[] values = ["Card|Driven", "Hand, Management", "The \"Big\" One", "a|b,c\"d"];
		var game = CollectedGameFactory.CreateDetailed(categories: values, mechanics: values, designers: values, artists: values, publishers: values, subdomains: values);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.Categories.ShouldBe(values);
		stored.Mechanics.ShouldBe(values);
		stored.Designers.ShouldBe(values);
		stored.Artists.ShouldBe(values);
		stored.Publishers.ShouldBe(values);
		stored.Subdomains.ShouldBe(values);
	}

	[Fact]
	[Trait("AC", "64UC3")]
	public async Task UpdateAsync_ChangedDetailsAndLists_ReturnsTheChange()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateDetailed(
			name: "Before",
			categories: ["One", "Two", "Three"],
			mechanics: ["Dice"],
			designers: ["Anna", "Bob"]);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		game.UpdateDetails(
			new GameName("After"),
			2021,
			"Changed description",
			new PlayerCount(2, 6),
			new PlayTime(45),
			30,
			60,
			new BggRating(6.5m),
			new BggWeight(3.25m),
			10,
			3,
			5,
			null,
			["Three", "One"],
			[],
			["Bob"],
			["New artist"],
			null,
			null);
		await repository.UpdateAsync(game, TestContext.Current.CancellationToken);
		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.Name.Value.ShouldBe("After");
		stored.Year.ShouldBe(2021);
		stored.Description.ShouldBe("Changed description");
		stored.PlayerCount.ShouldBe(new PlayerCount(2, 6));
		stored.PlayTime.ShouldBe(new PlayTime(45));
		stored.CoverImageUrl.ShouldBeNull();
		stored.Categories.ShouldBe(["Three", "One"]);
		stored.Mechanics.ShouldBeEmpty();
		stored.Designers.ShouldBe(["Bob"]);
		stored.Artists.ShouldBe(["New artist"]);
		stored.UpdatedAt.ShouldBe(game.UpdatedAt, _timestampTolerance);
		stored.AddedAt.ShouldBe(game.AddedAt, _timestampTolerance);
	}

	[Fact]
	[Trait("AC", "64UC4")]
	public async Task DeleteAsync_ExistingGame_RemovesOnlyThatGame()
	{
		var repository = await NewRepositoryAsync();
		var removed = CollectedGameFactory.CreateManual("Removed");
		var kept = CollectedGameFactory.CreateManual("Kept");
		await repository.AddAsync(removed, TestContext.Current.CancellationToken);
		await repository.AddAsync(kept, TestContext.Current.CancellationToken);

		await repository.DeleteAsync(removed.Id, TestContext.Current.CancellationToken);

		(await repository.GetByIdAsync(removed.Id, TestContext.Current.CancellationToken)).ShouldBeNull();
		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);
		all.Select(game => game.Id).ShouldBe([kept.Id]);
	}

	[Fact]
	[Trait("AC", "64UC5")]
	public async Task GetByIdAsync_BggDetails_ReturnsEveryValueUnchanged()
	{
		var repository = await NewRepositoryAsync();
		var collectionId = long.MaxValue - 5;
		var game = CollectedGameFactory.CreateDetailed(
			bggId: 174430,
			bggCollId: collectionId,
			bggRating: 8.2m,
			bggWeight: 3.9m,
			minAge: 14,
			minPlayers: 1,
			maxPlayers: 4,
			playTimeMinutes: 120,
			minPlayTimeMinutes: 90,
			maxPlayTimeMinutes: 150,
			bestPlayerCountMin: 2,
			bestPlayerCountMax: 3);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.BggId.ShouldBe(game.BggId);
		stored.BggCollId.ShouldBe(collectionId);
		stored.BggRating.ShouldBe(game.BggRating);
		stored.BggWeight.ShouldBe(game.BggWeight);
		stored.MinAge.ShouldBe(14);
		stored.PlayerCount.ShouldBe(new PlayerCount(1, 4));
		stored.PlayTime.ShouldBe(new PlayTime(120));
		stored.MinPlayTimeMinutes.ShouldBe(90);
		stored.MaxPlayTimeMinutes.ShouldBe(150);
		stored.BestPlayerCountMin.ShouldBe(2);
		stored.BestPlayerCountMax.ShouldBe(3);
	}

	[Fact]
	[Trait("AC", "64UC6")]
	public async Task GetByIdAsync_ParentWithTwoExpansions_ReturnsExpansionCountTwo()
	{
		var repository = await NewRepositoryAsync();
		var parent = CollectedGameFactory.CreateManual("Parent");
		await repository.AddAsync(parent, TestContext.Current.CancellationToken);
		await repository.AddAsync(CollectedGameFactory.CreateDetailed(name: "First", parentGameId: parent.Id), TestContext.Current.CancellationToken);
		await repository.AddAsync(CollectedGameFactory.CreateDetailed(name: "Second", parentGameId: parent.Id), TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(parent.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.ExpansionCount.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "64UC6")]
	public async Task GetAllAsync_ParentWithTwoExpansions_ReturnsCountsAndParentLinks()
	{
		var repository = await NewRepositoryAsync();
		var parent = CollectedGameFactory.CreateManual("Parent");
		var first = CollectedGameFactory.CreateDetailed(name: "First", parentGameId: parent.Id);
		var second = CollectedGameFactory.CreateDetailed(name: "Second", parentGameId: parent.Id);
		await repository.AddAsync(parent, TestContext.Current.CancellationToken);
		await repository.AddAsync(first, TestContext.Current.CancellationToken);
		await repository.AddAsync(second, TestContext.Current.CancellationToken);

		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);

		all.Single(game => game.Id == parent.Id).ExpansionCount.ShouldBe(2);
		foreach (var expansion in all.Where(game => game.Id != parent.Id))
		{
			expansion.ParentGameId.ShouldBe(parent.Id);
			expansion.ExpansionCount.ShouldBe(0);
		}
	}

	[Fact]
	[Trait("AC", "64UC7")]
	public async Task GetAllAsync_BggAndManualGames_ReturnsEachWithItsOwnBggId()
	{
		var repository = await NewRepositoryAsync();
		var first = CollectedGameFactory.CreateFromBgg("First", bggId: 101);
		var second = CollectedGameFactory.CreateFromBgg("Second", bggId: 202);
		var manual = CollectedGameFactory.CreateManual("Manual");
		await repository.AddAsync(first, TestContext.Current.CancellationToken);
		await repository.AddAsync(second, TestContext.Current.CancellationToken);
		await repository.AddAsync(manual, TestContext.Current.CancellationToken);

		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);

		all.Single(game => game.Id == first.Id).BggId.ShouldBe(new BggGameId(101));
		all.Single(game => game.Id == second.Id).BggId.ShouldBe(new BggGameId(202));
		var storedManual = all.Single(game => game.Id == manual.Id);
		storedManual.BggId.ShouldBeNull();
		storedManual.IsBggSourced.ShouldBeFalse();
		all.Single(game => game.Id == first.Id).IsBggSourced.ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "64UC8")]
	public async Task GetAllAsync_FreshlyMigratedDatabase_ReturnsEmptyList()
	{
		var repository = await NewRepositoryAsync();

		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);

		all.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC15")]
	public async Task GetAllAsync_GamesWithEveryStatus_RoundTripsTheStatus()
	{
		var repository = await NewRepositoryAsync();
		var pending = CollectedGameFactory.CreateFromBgg("Pending game", bggId: 1, bggCollId: null, bggStatus: BggStatus.Pending);
		var sent = CollectedGameFactory.CreateFromBgg("Sent game", bggId: 2);
		var failed = CollectedGameFactory.CreateFromBgg("Failed game", bggId: 3, bggCollId: null, bggStatus: BggStatus.Failed);
		var manual = CollectedGameFactory.CreateManual("Manual game");
		foreach (var game in new[] { pending, sent, failed, manual })
			await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);

		all.Single(g => g.Id == pending.Id).BggStatus.ShouldBe(BggStatus.Pending);
		all.Single(g => g.Id == sent.Id).BggStatus.ShouldBe(BggStatus.Sent);
		all.Single(g => g.Id == failed.Id).BggStatus.ShouldBe(BggStatus.Failed);
		all.Single(g => g.Id == manual.Id).BggStatus.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "111UC6")]
	public async Task UpdateBggStatusAsync_PendingGame_StoresSentAndCollectionItemIdAndLeavesOtherValues()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Catan", bggCollId: null, bggStatus: BggStatus.Pending);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var loaded = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		loaded.ShouldNotBeNull();

		loaded.MarkBggSent(555);
		await repository.UpdateBggStatusAsync(loaded, TestContext.Current.CancellationToken);
		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.BggStatus.ShouldBe(BggStatus.Sent);
		stored.BggCollId.ShouldBe(555);
		stored.Name.Value.ShouldBe("Catan");
		stored.UpdatedAt.ShouldBe(game.UpdatedAt, _timestampTolerance);
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task UpdateBggStatusAsync_FailedGame_StoresFailedAndKeepsTheCollectionItemId()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Catan", bggCollId: 12, bggStatus: BggStatus.Pending);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		game.MarkBggFailed();
		await repository.UpdateBggStatusAsync(game, TestContext.Current.CancellationToken);
		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.BggStatus.ShouldBe(BggStatus.Failed);
		stored.BggCollId.ShouldBe(12);
	}

	[Fact]
	[Trait("AC", "183UC15")]
	public async Task GetByIdsAsync_SomeOfTheStoredGames_ReturnsOnlyThoseWithoutRefreshTimes()
	{
		var repository = await NewRepositoryAsync();
		var first = CollectedGameFactory.CreateFromBgg("First", bggId: 101);
		var other = CollectedGameFactory.CreateFromBgg("Other", bggId: 202);
		var second = CollectedGameFactory.CreateDetailed(name: "Second", parentGameId: first.Id);
		foreach (var game in new[] { first, other, second })
		{
			await repository.AddAsync(game, TestContext.Current.CancellationToken);
		}

		var stored = await repository.GetByIdsAsync([first.Id, second.Id], TestContext.Current.CancellationToken);

		stored.Select(g => g.Id).ShouldBe([first.Id, second.Id], ignoreOrder: true);
		stored.Single(g => g.Id == first.Id).ExpansionCount.ShouldBe(1);
		stored.ShouldAllBe(g => g.LastRefreshedAt == null && g.LastChangedAt == null);
	}

	[Fact]
	[Trait("AC", "142UC1")]
	public async Task UpdateRefreshedAsync_RefreshedGame_StoresTheNewValuesAndTimesAndKeepsTheRest()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateDetailed(
			bggId: 13, categories: ["Old"], mechanics: ["Old"], designers: ["Anna"], minPlayers: 3, maxPlayers: 4);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var refreshedAt = new DateTime(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

		game.RefreshFromBgg(
			new BggRating(8.4m), new BggWeight(3.6m), 3, 4, new PlayTime(75), 45, 100, 13, "New description",
			["Economic"], ["Network", "Trading"], null, null, ["4", "8+"], 8, refreshedAt);
		await repository.UpdateRefreshedAsync(game, TestContext.Current.CancellationToken);
		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.BggRating.ShouldBe(new BggRating(8.4m));
		stored.BggWeight.ShouldBe(new BggWeight(3.6m));
		stored.BestPlayerCountMin.ShouldBe(3);
		stored.BestPlayerCountMax.ShouldBe(4);
		stored.PlayTime.ShouldBe(new PlayTime(75));
		stored.MinPlayTimeMinutes.ShouldBe(45);
		stored.MaxPlayTimeMinutes.ShouldBe(100);
		stored.MinAge.ShouldBe(13);
		stored.Description.ShouldBe("New description");
		stored.Categories.ShouldBe(["Economic"]);
		stored.Mechanics.ShouldBe(["Network", "Trading"]);
		stored.BggBestPlayerCounts.ShouldBe(["4", "8+"]);
		stored.BggCommunityAge.ShouldBe(8);
		stored.UpdatedAt.ShouldBe(refreshedAt);
		stored.LastChangedAt.ShouldBe(refreshedAt);
		stored.LastRefreshedAt.ShouldBe(refreshedAt);
		stored.Name.ShouldBe(game.Name);
		stored.Year.ShouldBe(game.Year);
		stored.PlayerCount.ShouldBe(new PlayerCount(3, 4));
		stored.Designers.ShouldBe(["Anna"]);
		stored.CoverImageUrl.ShouldBe(game.CoverImageUrl);
	}

	[Fact]
	[Trait("AC", "143UC3")]
	public async Task AddAsync_GameWithRatingCountAndRank_EveryReadReturnsBoth()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateDetailed(bggId: 13, ratingCount: 52900, rank: 512);

		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var reads = new[]
		{
			await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken),
			(await repository.GetAllAsync(TestContext.Current.CancellationToken)).Single(),
			(await repository.GetByIdsAsync([game.Id], TestContext.Current.CancellationToken)).Single()
		};
		foreach (var stored in reads)
		{
			stored.ShouldNotBeNull();
			stored.BggRatingCount.ShouldBe(new BggRatingCount(52900));
			stored.BggRank.ShouldBe(new BggRank(512));
		}
	}

	[Fact]
	[Trait("AC", "143UC4")]
	[Trait("AC", "143UC5")]
	public async Task UpdateRefreshedAsync_NewRatingCountAndRank_ReadReturnsThemAndTheChangeTime()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateStoredBgg(ratingCount: 52900, rank: 512);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var refreshedAt = new DateTime(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

		game.RefreshFromBgg(
			game.BggRating, game.BggWeight, game.BestPlayerCountMin, game.BestPlayerCountMax, game.PlayTime,
			game.MinPlayTimeMinutes, game.MaxPlayTimeMinutes, game.MinAge, game.Description,
			game.Categories, game.Mechanics, new BggRatingCount(53100), new BggRank(498), game.BggBestPlayerCounts, game.BggCommunityAge, refreshedAt);
		await repository.UpdateRefreshedAsync(game, TestContext.Current.CancellationToken);
		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);

		stored.ShouldNotBeNull();
		stored.BggRatingCount.ShouldBe(new BggRatingCount(53100));
		stored.BggRank.ShouldBe(new BggRank(498));
		stored.LastChangedAt.ShouldBe(refreshedAt);
	}

	[Fact]
	[Trait("AC", "142UC2")]
	public async Task MarkRefreshedAsync_SomeGames_MovesOnlyTheirLastRefreshTime()
	{
		var repository = await NewRepositoryAsync();
		var marked = CollectedGameFactory.CreateFromBgg("Marked", bggId: 101);
		var other = CollectedGameFactory.CreateFromBgg("Other", bggId: 202);
		await repository.AddAsync(marked, TestContext.Current.CancellationToken);
		await repository.AddAsync(other, TestContext.Current.CancellationToken);
		var refreshedAt = new DateTime(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

		await repository.MarkRefreshedAsync([marked.Id], refreshedAt, TestContext.Current.CancellationToken);

		var all = await repository.GetAllAsync(TestContext.Current.CancellationToken);
		var stored = all.Single(g => g.Id == marked.Id);
		stored.LastRefreshedAt.ShouldBe(refreshedAt);
		stored.LastChangedAt.ShouldBeNull();
		stored.UpdatedAt.ShouldBe(marked.UpdatedAt, _timestampTolerance);
		all.Single(g => g.Id == other.Id).LastRefreshedAt.ShouldBeNull();
	}

	[Theory]
	[Trait("AC", "193UC9")]
	[InlineData(OwnerValueSendState.Pending)]
	[InlineData(OwnerValueSendState.WaitingForBgg)]
	[InlineData(OwnerValueSendState.Failed)]
	public async Task UpdateOwnerValuesAsync_UnsentRating_RoundTripsTheSendStateAndTheRatingKnownFromBggInEveryRead(OwnerValueSendState state)
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Rated", bggId: 102);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var requestId = Guid.NewGuid();
		game.ImportOwnerValues(new OwnerValues(6m, null, [], null), DateTime.UtcNow);
		game.SetOwnerRating(new OwnerRating(8.5m), requestId);
		if (state == OwnerValueSendState.WaitingForBgg)
			game.MarkOwnerValueWaiting(OwnerValueKind.Rating, requestId);
		if (state == OwnerValueSendState.Failed)
			game.MarkOwnerValueFailed(OwnerValueKind.Rating, requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var byId = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		byId.ShouldNotBeNull();
		byId.RatingSendState.ShouldBe(state);
		byId.RatingKnownOnBgg.ShouldBe(6m);
		byId.OwnerValues.Rating.ShouldBe(8.5m);
		var all = (await repository.GetAllAsync(TestContext.Current.CancellationToken)).Single(g => g.Id == game.Id);
		all.RatingSendState.ShouldBe(state);
		all.RatingKnownOnBgg.ShouldBe(6m);
		var byIds = (await repository.GetByIdsAsync([game.Id], TestContext.Current.CancellationToken)).Single();
		byIds.RatingSendState.ShouldBe(state);
		byIds.RatingKnownOnBgg.ShouldBe(6m);
	}

	[Theory]
	[Trait("AC", "194UC3")]
	[InlineData(OwnerValueSendState.Pending)]
	[InlineData(OwnerValueSendState.WaitingForBgg)]
	[InlineData(OwnerValueSendState.Failed)]
	public async Task UpdateOwnerValuesAsync_UnsentWeightVote_RoundTripsTheSendStateAndTheVoteKnownFromBggInEveryReadAndLeavesTheRating(OwnerValueSendState state)
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Voted", bggId: 103);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var requestId = Guid.NewGuid();
		game.ImportOwnerValues(new OwnerValues(6.25m, 2, [], null), DateTime.UtcNow);
		game.SetOwnerWeightVote(new OwnerWeightVote(4), requestId);
		if (state == OwnerValueSendState.WaitingForBgg)
			game.MarkOwnerValueWaiting(OwnerValueKind.Weight, requestId);
		if (state == OwnerValueSendState.Failed)
			game.MarkOwnerValueFailed(OwnerValueKind.Weight, requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var byId = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		byId.ShouldNotBeNull();
		byId.PendingWeightRequestId.ShouldBe(requestId);
		byId.WeightSendState.ShouldBe(state);
		byId.WeightKnownOnBgg.ShouldBe(2);
		byId.OwnerValues.WeightVote.ShouldBe(4);
		byId.RatingSendState.ShouldBeNull();
		byId.OwnerValues.Rating.ShouldBe(6.25m);
		var all = (await repository.GetAllAsync(TestContext.Current.CancellationToken)).Single(g => g.Id == game.Id);
		all.WeightSendState.ShouldBe(state);
		all.WeightKnownOnBgg.ShouldBe(2);
		var byIds = (await repository.GetByIdsAsync([game.Id], TestContext.Current.CancellationToken)).Single();
		byIds.WeightSendState.ShouldBe(state);
		byIds.WeightKnownOnBgg.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task UpdateOwnerValuesAsync_CancelledWeightSend_StoresNoSendStateAndTheVoteKnownFromBgg()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Voted", bggId: 103);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		game.ImportOwnerValues(new OwnerValues(null, 2, [], null), DateTime.UtcNow);
		var requestId = Guid.NewGuid();
		game.SetOwnerWeightVote(new OwnerWeightVote(4), requestId);
		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);
		game.CancelOwnerValueSend(OwnerValueKind.Weight, requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		stored.ShouldNotBeNull();
		stored.OwnerValues.WeightVote.ShouldBe(2);
		stored.WeightSendState.ShouldBeNull();
		stored.WeightKnownOnBgg.ShouldBeNull();
		stored.PendingWeightRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC9")]
	public async Task UpdateOwnerValuesAsync_CancelledSend_StoresNoSendStateAndTheRatingKnownFromBgg()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Rated", bggId: 102);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		game.ImportOwnerValues(new OwnerValues(6m, null, [], null), DateTime.UtcNow);
		var requestId = Guid.NewGuid();
		game.SetOwnerRating(new OwnerRating(8.5m), requestId);
		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);
		game.CancelOwnerValueSend(OwnerValueKind.Rating, requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		stored.ShouldNotBeNull();
		stored.OwnerValues.Rating.ShouldBe(6m);
		stored.RatingSendState.ShouldBeNull();
		stored.RatingKnownOnBgg.ShouldBeNull();
		stored.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task UpdateOwnerValuesAsync_ImportedGame_KeepsTheNineColumnsAndNothingElse()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Imported", bggId: 101);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var importedAt = new DateTime(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);
		game.ImportOwnerValues(new OwnerValues(7.25m, 2, ["4", "More than 6"], 10), importedAt);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		stored.ShouldNotBeNull();
		stored.OwnerValues.Rating.ShouldBe(7.25m);
		stored.OwnerValues.WeightVote.ShouldBe(2);
		stored.OwnerValues.BestPlayerCounts.ShouldBe(["4", "More than 6"]);
		stored.OwnerValues.AgeVote.ShouldBe(10);
		stored.ImportedOwnerValues.Rating.ShouldBe(7.25m);
		stored.ImportedOwnerValues.WeightVote.ShouldBe(2);
		stored.ImportedOwnerValues.BestPlayerCounts.ShouldBe(["4", "More than 6"]);
		stored.ImportedOwnerValues.AgeVote.ShouldBe(10);
		stored.OwnerValuesImportedAt!.Value.ShouldBe(importedAt, _timestampTolerance);
		stored.UpdatedAt.ShouldBe(game.UpdatedAt, _timestampTolerance);
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task UpdateOwnerValuesAsync_PendingRating_KeepsTheRatingAndTheMarkInEveryRead()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Rated", bggId: 102);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var requestId = Guid.NewGuid();
		game.SetOwnerRating(new OwnerRating(8.5m), requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var byId = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		byId.ShouldNotBeNull();
		byId.OwnerValues.Rating.ShouldBe(8.5m);
		byId.PendingRatingRequestId.ShouldBe(requestId);
		(await repository.GetAllAsync(TestContext.Current.CancellationToken)).Single(g => g.Id == game.Id).PendingRatingRequestId.ShouldBe(requestId);
		(await repository.GetByIdsAsync([game.Id], TestContext.Current.CancellationToken)).Single().PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task UpdateOwnerValuesAsync_RatingMarkedSent_StoresNoMarkAndKeepsTheRating()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Rated", bggId: 102);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);
		var requestId = Guid.NewGuid();
		game.SetOwnerRating(new OwnerRating(8.5m), requestId);
		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);
		game.MarkOwnerValueSent(OwnerValueKind.Rating, requestId);

		await repository.UpdateOwnerValuesAsync(game, TestContext.Current.CancellationToken);

		var stored = await repository.GetByIdAsync(game.Id, TestContext.Current.CancellationToken);
		stored.ShouldNotBeNull();
		stored.OwnerValues.Rating.ShouldBe(8.5m);
		stored.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task GetAllAsync_GameNeverImported_HasNoOwnerValuesAndNoImportTime()
	{
		var repository = await NewRepositoryAsync();
		var game = CollectedGameFactory.CreateFromBgg("Never", bggId: 102);
		await repository.AddAsync(game, TestContext.Current.CancellationToken);

		var stored = (await repository.GetAllAsync(TestContext.Current.CancellationToken)).Single();

		stored.OwnerValues.HasAny.ShouldBeFalse();
		stored.ImportedOwnerValues.HasAny.ShouldBeFalse();
		stored.OwnerValuesImportedAt.ShouldBeNull();
	}

	private async Task<PostgresCollectedGameRepository> NewRepositoryAsync()
	{
		var connectionString = await _postgres.CreateDatabaseAsync();
		await new DatabaseMigrationRunner(connectionString, EmbeddedMigrationScripts.Load()).RunAsync(TestContext.Current.CancellationToken);
		return new PostgresCollectedGameRepository(connectionString);
	}
}