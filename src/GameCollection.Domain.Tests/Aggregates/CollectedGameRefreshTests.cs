using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Events;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameRefreshTests
{
	private static readonly DateTime _first = new(2026, 11, 20, 4, 30, 0, DateTimeKind.Utc);
	private static readonly DateTime _second = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "142UC1")]
	public void RefreshFromBgg_EveryValueDiffers_HoldsTheNewValuesAndTheChangeTime()
	{
		var game = CollectedGameFactory.CreateStoredBgg();

		var changed = Refresh(game, _second, new Answer(
			Rating: 8.4m,
			Weight: 3.6m,
			BestMin: 2,
			BestMax: 5,
			PlayTime: 75,
			MinPlayTime: 45,
			MaxPlayTime: 100,
			MinAge: 13,
			Description: "Harbour masters chart a quieter coastline.",
			Categories: ["Economic"],
			Mechanics: ["Network and Route Building"],
			RatingCount: null,
			Rank: null,
			BestCounts: [],
			CommunityAge: null));

		changed.ShouldBeTrue();
		game.BggRating.ShouldBe(new BggRating(8.4m));
		game.BggWeight.ShouldBe(new BggWeight(3.6m));
		game.BestPlayerCountMin.ShouldBe(2);
		game.BestPlayerCountMax.ShouldBe(5);
		game.PlayTime.ShouldBe(new PlayTime(75));
		game.MinPlayTimeMinutes.ShouldBe(45);
		game.MaxPlayTimeMinutes.ShouldBe(100);
		game.MinAge.ShouldBe(13);
		game.Description.ShouldBe("Harbour masters chart a quieter coastline.");
		game.Categories.ShouldBe(["Economic"]);
		game.Mechanics.ShouldBe(["Network and Route Building"]);
		game.UpdatedAt.ShouldBe(_second);
		game.LastChangedAt.ShouldBe(_second);
		game.LastRefreshedAt.ShouldBe(_second);
		game.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<GameDetailsUpdated>();
	}

	[Theory]
	[InlineData("rating")]
	[InlineData("weight")]
	[InlineData("bestMin")]
	[InlineData("bestMax")]
	[InlineData("playTime")]
	[InlineData("minPlayTime")]
	[InlineData("maxPlayTime")]
	[InlineData("minAge")]
	[InlineData("description")]
	[InlineData("categories")]
	[InlineData("mechanicsOrder")]
	[InlineData("bestCounts")]
	[InlineData("communityAge")]
	[Trait("AC", "142UC1")]
	public void RefreshFromBgg_OneValueDiffers_IsAChange(string value)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		var stored = Stored(game);
		var answer = value switch
		{
			"rating" => stored with { Rating = 8.4m },
			"weight" => stored with { Weight = null },
			"bestMin" => stored with { BestMin = 2 },
			"bestMax" => stored with { BestMax = null },
			"playTime" => stored with { PlayTime = 75 },
			"minPlayTime" => stored with { MinPlayTime = 45 },
			"maxPlayTime" => stored with { MaxPlayTime = 100 },
			"minAge" => stored with { MinAge = 13 },
			"description" => stored with { Description = "trade and build." },
			"categories" => stored with { Categories = [] },
			"mechanicsOrder" => stored with { Mechanics = ["Trading", "Dice Rolling"] },
			"bestCounts" => stored with { BestCounts = ["4", "5"] },
			"communityAge" => stored with { CommunityAge = 8 },
			_ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
		};

		var changed = Refresh(game, _second, answer);

		changed.ShouldBeTrue();
		Stored(game).ShouldBeEquivalentTo(answer);
		game.LastChangedAt.ShouldBe(_second);
	}

	[Fact]
	[Trait("AC", "190UC6")]
	public void RefreshFromBgg_NewBestPlayerCountsAndCommunityAge_ChangesTheGameAndStoresBoth()
	{
		var game = CollectedGameFactory.CreateStoredBgg();

		var changed = Refresh(game, _second, Stored(game) with { BestCounts = ["4", "8+"], CommunityAge = 8 });

		changed.ShouldBeTrue();
		game.BggBestPlayerCounts.ShouldBe(["4", "8+"]);
		game.BggCommunityAge.ShouldBe(8);
		game.LastChangedAt.ShouldBe(_second);
	}

	[Fact]
	[Trait("AC", "142UC2")]
	public void RefreshFromBgg_SameValues_MovesOnlyTheLastRefreshTime()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		Refresh(game, _first, Stored(game) with { Rating = 8.4m });
		var before = Stored(game);
		game.ClearDomainEvents();

		var changed = Refresh(game, _second, Stored(game));

		changed.ShouldBeFalse();
		Stored(game).ShouldBeEquivalentTo(before);
		game.UpdatedAt.ShouldBe(_first);
		game.LastChangedAt.ShouldBe(_first);
		game.LastRefreshedAt.ShouldBe(_second);
		game.DomainEvents.ShouldBeEmpty();
	}

	[Theory]
	[InlineData(53100, 512)]
	[InlineData(52900, 498)]
	[InlineData(null, 512)]
	[InlineData(52900, null)]
	[Trait("AC", "143UC4")]
	public void RefreshFromBgg_RatingCountOrRankDiffers_HoldsTheNewValuesAndTheChangeTime(int? ratingCount, int? rank)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ratingCount: 52900, rank: 512);

		var changed = Refresh(game, _second, Stored(game) with { RatingCount = ratingCount, Rank = rank });

		changed.ShouldBeTrue();
		(game.BggRatingCount?.Value, game.BggRank?.Value).ShouldBe((ratingCount, rank));
		game.UpdatedAt.ShouldBe(_second);
		game.LastChangedAt.ShouldBe(_second);
		game.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<GameDetailsUpdated>();
	}

	[Fact]
	[Trait("AC", "143UC4")]
	public void RefreshFromBgg_FirstRatingCountAndRankOfAStoredGame_IsAChange()
	{
		var game = CollectedGameFactory.CreateStoredBgg();

		var changed = Refresh(game, _second, Stored(game) with { RatingCount = 52900, Rank = 512 });

		changed.ShouldBeTrue();
		game.LastChangedAt.ShouldBe(_second);
	}

	[Fact]
	[Trait("AC", "143UC4")]
	public void RefreshFromBgg_SameRatingCountAndRank_IsNotAChange()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ratingCount: 52900, rank: 512);

		var changed = Refresh(game, _second, Stored(game));

		changed.ShouldBeFalse();
		game.LastChangedAt.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "183UC11")]
	public void RefreshFromBgg_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => Refresh(game, _second, Stored(game)));
	}

	private static Answer Stored(CollectedGame game) => new(
		game.BggRating?.Value,
		game.BggWeight?.Value,
		game.BestPlayerCountMin,
		game.BestPlayerCountMax,
		game.PlayTime?.Minutes,
		game.MinPlayTimeMinutes,
		game.MaxPlayTimeMinutes,
		game.MinAge,
		game.Description,
		game.Categories.ToList(),
		game.Mechanics.ToList(),
		game.BggRatingCount?.Value,
		game.BggRank?.Value,
		game.BggBestPlayerCounts.ToList(),
		game.BggCommunityAge);

	private static bool Refresh(CollectedGame game, DateTime at, Answer answer) =>
		game.RefreshFromBgg(
			answer.Rating is { } rating ? new BggRating(rating) : null,
			answer.Weight is { } weight ? new BggWeight(weight) : null,
			answer.BestMin,
			answer.BestMax,
			answer.PlayTime is { } minutes ? new PlayTime(minutes) : null,
			answer.MinPlayTime,
			answer.MaxPlayTime,
			answer.MinAge,
			answer.Description,
			answer.Categories,
			answer.Mechanics,
			answer.RatingCount is { } ratingCount ? new BggRatingCount(ratingCount) : null,
			answer.Rank is { } rank ? new BggRank(rank) : null,
			answer.BestCounts,
			answer.CommunityAge,
			at);

	private sealed record Answer(
		decimal? Rating,
		decimal? Weight,
		int? BestMin,
		int? BestMax,
		int? PlayTime,
		int? MinPlayTime,
		int? MaxPlayTime,
		int? MinAge,
		string? Description,
		List<string> Categories,
		List<string> Mechanics,
		int? RatingCount,
		int? Rank,
		List<string> BestCounts,
		int? CommunityAge);
}