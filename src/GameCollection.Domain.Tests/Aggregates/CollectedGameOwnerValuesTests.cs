using GameCollection.Domain.Events;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameOwnerValuesTests
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "191UC8")]
	public void ImportOwnerValues_BggGame_HoldsMyValuesTheImportedCopyAndTheTime()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		var values = new OwnerValues(8.5m, 2, ["4"], 10);

		game.ImportOwnerValues(values, _importedAt);

		game.OwnerValues.ShouldBe(values);
		game.ImportedOwnerValues.ShouldBe(values);
		game.OwnerValuesImportedAt.ShouldBe(_importedAt);
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public void ImportOwnerValues_BggGame_LeavesTheCommunityValuesAndTheChangeTimesAlone()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ratingCount: 120);
		var rating = game.BggRating;
		var updatedAt = game.UpdatedAt;
		var changedAt = game.LastChangedAt;
		var refreshedAt = game.LastRefreshedAt;

		game.ImportOwnerValues(new OwnerValues(8.5m, null, [], null), _importedAt);

		game.BggRating.ShouldBe(rating);
		game.UpdatedAt.ShouldBe(updatedAt);
		game.LastChangedAt.ShouldBe(changedAt);
		game.LastRefreshedAt.ShouldBe(refreshedAt);
		game.DomainEvents.ShouldNotContain(e => e is GameDetailsUpdated);
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public void ImportOwnerValues_SecondImport_ReplacesTheFirst()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		game.ImportOwnerValues(new OwnerValues(8.5m, 2, ["4"], 10), _importedAt);

		game.ImportOwnerValues(OwnerValues.None, _importedAt.AddDays(1));

		game.OwnerValues.HasAny.ShouldBeFalse();
		game.ImportedOwnerValues.HasAny.ShouldBeFalse();
		game.OwnerValuesImportedAt.ShouldBe(_importedAt.AddDays(1));
	}

	[Fact]
	[Trait("AC", "191UC10")]
	public void ImportOwnerValues_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => game.ImportOwnerValues(OwnerValues.None, _importedAt));
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public void Create_NewGame_HasNoOwnerValuesAndNoImportTime()
	{
		var game = CollectedGameFactory.CreateFromBgg();

		game.OwnerValues.HasAny.ShouldBeFalse();
		game.ImportedOwnerValues.HasAny.ShouldBeFalse();
		game.OwnerValuesImportedAt.ShouldBeNull();
	}

	[Theory]
	[InlineData(0.9)]
	[InlineData(10.1)]
	[Trait("AC", "191UC8")]
	public void OwnerValues_RatingOutsideOneToTen_Throws(double rating)
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerValues((decimal)rating, null, [], null));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(6)]
	[Trait("AC", "191UC8")]
	public void OwnerValues_WeightVoteOutsideOneToFive_Throws(int vote)
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerValues(null, vote, [], null));
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public void OwnerValues_AgeVoteThatBggDoesNotOffer_Throws()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerValues(null, null, [], 7));
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public void OwnerValues_EmptyPlayerCountLabel_Throws()
	{
		Should.Throw<ArgumentException>(() => new OwnerValues(null, null, [" "], null));
	}
}
