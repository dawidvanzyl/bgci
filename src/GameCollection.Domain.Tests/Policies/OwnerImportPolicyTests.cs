using GameCollection.Domain.Policies;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Policies;

public sealed class OwnerImportPolicyTests
{
	private static readonly DateTime _now = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "191UC9")]
	public void SelectDue_SentGameRefreshedTodayAndNeverImported_IsDue()
	{
		var game = CollectedGameFactory.CreateStoredBgg(lastRefreshedAt: _now);

		OwnerImportPolicy.SelectDue([game], _now).ShouldBe([game]);
	}

	[Fact]
	[Trait("AC", "191UC9")]
	public void SelectDue_GameImportedTodayThatTheRefreshDoesNotSelect_IsNotDue()
	{
		var game = CollectedGameFactory.CreateStoredBgg(lastRefreshedAt: _now, ownerValuesImportedAt: _now);

		OwnerImportPolicy.SelectDue([game], _now).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "191UC9")]
	public void SelectDue_GameImportedEarlierThatTheRefreshSelects_IsDue()
	{
		var game = CollectedGameFactory.CreateStoredBgg(year: 2026, lastRefreshedAt: _now.AddDays(-7), ownerValuesImportedAt: _now.AddDays(-7));

		OwnerImportPolicy.SelectDue([game], _now).ShouldBe([game]);
	}

	[Fact]
	[Trait("AC", "191UC9")]
	public void SelectDue_NeverImportedGamesComeFirst()
	{
		var imported = CollectedGameFactory.CreateStoredBgg("Imported", bggId: 1, year: 2026, lastRefreshedAt: _now.AddDays(-30), ownerValuesImportedAt: _now.AddDays(-30));
		var never = CollectedGameFactory.CreateStoredBgg("Never", bggId: 2, year: 2026, lastRefreshedAt: _now);

		OwnerImportPolicy.SelectDue([imported, never], _now).ShouldBe([never, imported]);
	}

	[Fact]
	[Trait("AC", "191UC10")]
	public void SelectDue_GameAddedByHand_IsNeverSelected()
	{
		OwnerImportPolicy.SelectDue([CollectedGameFactory.CreateManual()], _now).ShouldBeEmpty();
	}

	[Theory]
	[InlineData(BggStatus.Pending)]
	[InlineData(BggStatus.Failed)]
	[Trait("AC", "191UC10")]
	public void SelectDue_BggGameThatIsNotSent_IsNeverSelected(BggStatus status)
	{
		var game = CollectedGameFactory.CreateFromBgg(bggCollId: null, bggStatus: status);

		OwnerImportPolicy.SelectDue([game], _now).ShouldBeEmpty();
		OwnerImportPolicy.CanImport(game).ShouldBeFalse();
	}
}
