using GameCollection.Domain.Policies;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Policies;

public sealed class BggRefreshPolicyTests
{
	private static readonly DateTime _now = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	[Theory]
	[InlineData(2027, 7, true)]
	[InlineData(2026, 7, true)]
	[InlineData(2025, 8, true)]
	[InlineData(2024, 13, true)]
	[InlineData(2026, 6, false)]
	[InlineData(2024, 6, false)]
	[Trait("AC", "142UC3")]
	public void IsDue_RecentGame_IsDueSevenDaysAfterItsLastRefresh(int year, int daysAgo, bool expected)
	{
		BggRefreshPolicy.IsDue(year, _now.AddDays(-daysAgo), _now).ShouldBe(expected);
	}

	[Theory]
	[InlineData("2026-11-26T23:59:00Z", "2026-12-03T00:01:00Z", true)]
	[InlineData("2026-11-27T00:01:00Z", "2026-12-03T23:59:00Z", false)]
	[Trait("AC", "142UC3")]
	public void IsDue_RecentGame_CountsCalendarDays(string lastRefreshedAt, string now, bool expected)
	{
		BggRefreshPolicy.IsDue(2026, Utc(lastRefreshedAt), Utc(now)).ShouldBe(expected);
	}

	[Theory]
	[InlineData(2023, 8, false)]
	[InlineData(2018, 8, false)]
	[InlineData(2018, 29, false)]
	[InlineData(2018, 30, true)]
	[Trait("AC", "142UC4")]
	public void IsDue_OlderGame_IsDueThirtyDaysAfterItsLastRefresh(int year, int daysAgo, bool expected)
	{
		BggRefreshPolicy.IsDue(year, _now.AddDays(-daysAgo), _now).ShouldBe(expected);
	}

	[Theory]
	[InlineData(29, false)]
	[InlineData(30, true)]
	[InlineData(45, true)]
	[Trait("AC", "142UC5")]
	public void IsDue_GameWithoutAYear_IsDueThirtyDaysAfterItsLastRefresh(int daysAgo, bool expected)
	{
		BggRefreshPolicy.IsDue(null, _now.AddDays(-daysAgo), _now).ShouldBe(expected);
	}

	[Fact]
	[Trait("AC", "142UC5")]
	public void IsDue_GameNeverRefreshed_IsDue()
	{
		BggRefreshPolicy.IsDue(null, null, _now).ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "142UC6")]
	public void SelectDue_GamesOfBothTiers_SelectsTheDueOnesStalestFirst()
	{
		var a = CollectedGameFactory.CreateStoredBgg("A", bggId: 1, year: 2025, lastRefreshedAt: Utc("2026-11-20T04:30:00Z"));
		var b = CollectedGameFactory.CreateStoredBgg("B", bggId: 2, year: 2018, lastRefreshedAt: Utc("2026-11-25T04:30:00Z"));
		var c = CollectedGameFactory.CreateStoredBgg("C", bggId: 3, year: 2010, lastRefreshedAt: Utc("2026-10-30T04:30:00Z"));
		var d = CollectedGameFactory.CreateStoredBgg("D", bggId: 4, year: null);
		var e = CollectedGameFactory.CreateStoredBgg("E", bggId: 5, year: 2026, lastRefreshedAt: Utc("2026-11-30T04:30:00Z"));

		var selected = BggRefreshPolicy.SelectDue([a, b, c, d, e, CollectedGameFactory.CreateManual()], _now);

		selected.Select(g => g.Name.Value).ShouldBe(["D", "C", "A"]);
	}

	[Fact]
	[Trait("AC", "142UC6")]
	public void SelectDue_GamesNeverRefreshed_OrdersThemByTheTimeTheyWereAdded()
	{
		var later = CollectedGameFactory.CreateStoredBgg("Later", bggId: 1, addedAt: Utc("2026-02-01T00:00:00Z"));
		var earlier = CollectedGameFactory.CreateStoredBgg("Earlier", bggId: 2, addedAt: Utc("2026-01-01T00:00:00Z"));

		var selected = BggRefreshPolicy.SelectDue([later, earlier], _now);

		selected.ShouldBe([earlier, later]);
	}

	[Fact]
	[Trait("AC", "142UC8")]
	public void SelectDue_ExpansionNotDueOfADueGame_FollowsItsParent()
	{
		var parent = CollectedGameFactory.CreateStoredBgg("Parent", bggId: 1, lastRefreshedAt: _now.AddDays(-40));
		var expansion = CollectedGameFactory.CreateStoredBgg("Expansion", bggId: 2, lastRefreshedAt: _now.AddDays(-1), parentGameId: parent.Id);
		var other = CollectedGameFactory.CreateStoredBgg("Other", bggId: 3, lastRefreshedAt: _now.AddDays(-35));

		var selected = BggRefreshPolicy.SelectDue([other, expansion, parent], _now);

		selected.ShouldBe([parent, expansion, other]);
	}

	[Fact]
	[Trait("AC", "142UC8")]
	public void SelectDue_ExpansionDueItself_KeepsItsOwnPlaceAndIsSelectedOnce()
	{
		var parent = CollectedGameFactory.CreateStoredBgg("Parent", bggId: 1, lastRefreshedAt: _now.AddDays(-40));
		var other = CollectedGameFactory.CreateStoredBgg("Other", bggId: 2, lastRefreshedAt: _now.AddDays(-35));
		var expansion = CollectedGameFactory.CreateStoredBgg("Expansion", bggId: 3, lastRefreshedAt: _now.AddDays(-31), parentGameId: parent.Id);

		var selected = BggRefreshPolicy.SelectDue([expansion, other, parent], _now);

		selected.ShouldBe([parent, other, expansion]);
	}

	[Fact]
	[Trait("AC", "142UC8")]
	public void SelectDue_ExpansionOfAGameNotDue_IsLeftOut()
	{
		var parent = CollectedGameFactory.CreateStoredBgg("Parent", bggId: 1, lastRefreshedAt: _now.AddDays(-1));
		var expansion = CollectedGameFactory.CreateStoredBgg("Expansion", bggId: 2, lastRefreshedAt: _now.AddDays(-1), parentGameId: parent.Id);

		BggRefreshPolicy.SelectDue([parent, expansion], _now).ShouldBeEmpty();
	}

	private static DateTime Utc(string value) => DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
}