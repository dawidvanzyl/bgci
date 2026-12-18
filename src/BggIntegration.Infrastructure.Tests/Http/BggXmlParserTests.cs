using BggIntegration.Infrastructure.Http;
using Shouldly;
using System.Xml.Linq;
using Xunit;

namespace BggIntegration.Infrastructure.Tests.Http;

public sealed class BggXmlParserTests
{
	[Fact]
	[Trait("AC", "183UC6")]
	public void ParseSearchResults_ReturnsPrimaryNameAndYear()
	{
		var doc = XDocument.Parse("""
			<items>
			  <item id="13"><name type="primary" value="Catan"/><yearpublished value="1995"/></item>
			  <item id="14"><name type="alternate" value="Siedler"/></item>
			</items>
			""");

		var results = BggXmlParser.ParseSearchResults(doc);

		var result = results.ShouldHaveSingleItem();
		result.BggId.ShouldBe(13);
		result.Name.ShouldBe("Catan");
		result.Year.ShouldBe(1995);
	}

	[Fact]
	[Trait("AC", "142UC13")]
	public void ParseGameDetailsBatch_SeveralItemsWithStatistics_YieldsEachItemsDetailsByItsBggId()
	{
		var doc = XDocument.Parse("""
			<items>
			  <item type="boardgame" id="13"><name type="primary" value="Catan"/>
			    <statistics><ratings><average value="7.1"/><averageweight value="2.3"/></ratings></statistics></item>
			  <item type="boardgame" id="230802"><name type="primary" value="Azul"/>
			    <statistics><ratings><average value="7.8"/><averageweight value="1.8"/></ratings></statistics></item>
			  <item type="boardgameexpansion" id="325"><name type="primary" value="Seafarers"/>
			    <statistics><ratings><average value="7.4"/><averageweight value="2.5"/></ratings></statistics></item>
			  <item><name type="primary" value="No id"/></item>
			  <item id="unknown"><name type="primary" value="Bad id"/></item>
			</items>
			""");

		var details = BggXmlParser.ParseGameDetailsBatch(doc);

		details.Keys.ShouldBe([13, 230802, 325], ignoreOrder: true);
		(details[13].Name, details[13].AverageRating, details[13].AverageWeight).ShouldBe(("Catan", 7.1m, 2.3m));
		(details[230802].Name, details[230802].AverageRating, details[230802].AverageWeight).ShouldBe(("Azul", 7.8m, 1.8m));
		(details[325].Name, details[325].AverageRating, details[325].AverageWeight).ShouldBe(("Seafarers", 7.4m, 2.5m));
		details[325].BggId.ShouldBe(325);
	}

	[Fact]
	[Trait("AC", "143UC1")]
	public void ParseGameDetails_RatingCountAndBoardGameRank_HoldsBoth()
	{
		var doc = XDocument.Parse(ThingWithStatistics(
			"""<usersrated value="52900"/><ranks><rank type="family" name="strategygames" value="7"/><rank type="subtype" name="boardgame" value="512"/></ranks>"""));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		(details.RatingCount, details.Rank).ShouldBe((52900, 512));
	}

	[Fact]
	[Trait("AC", "143UC1")]
	public void ParseGameDetailsBatch_RatingCountAndBoardGameRank_HoldsBoth()
	{
		var doc = XDocument.Parse(ThingWithStatistics(
			"""<usersrated value="52900"/><ranks><rank type="subtype" name="boardgame" value="512"/></ranks>"""));

		var details = BggXmlParser.ParseGameDetailsBatch(doc)[13];

		(details.RatingCount, details.Rank).ShouldBe((52900, 512));
	}

	[Fact]
	[Trait("AC", "143UC2")]
	public void ParseGameDetails_BoardGameRankNotRanked_HoldsNoRankAndStillTheCount()
	{
		var doc = XDocument.Parse(ThingWithStatistics(
			"""<usersrated value="18400"/><ranks><rank type="subtype" name="boardgame" value="Not Ranked"/><rank type="family" name="strategygames" value="7"/></ranks>"""));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.Rank.ShouldBeNull();
		details.RatingCount.ShouldBe(18400);
	}

	[Theory]
	[Trait("AC", "183UC7")]
	[InlineData("")]
	[InlineData("""<usersrated value="-1"/><ranks><rank type="subtype" name="boardgame" value="0"/></ranks>""")]
	[InlineData("""<usersrated value="many"/><ranks><rank type="family" name="boardgame" value="7"/></ranks>""")]
	public void ParseGameDetails_NoUsableCountOrRank_HoldsNeither(string statistics)
	{
		var details = BggXmlParser.ParseGameDetails(XDocument.Parse(ThingWithStatistics(statistics)), 13);

		details.ShouldNotBeNull();
		details.RatingCount.ShouldBeNull();
		details.Rank.ShouldBeNull();
	}

	private static string ThingWithStatistics(string ratings) =>
		$"""<items><item type="boardgame" id="13"><name type="primary" value="Catan"/><statistics><ratings>{ratings}</ratings></statistics></item></items>""";

	[Fact]
	[Trait("AC", "183UC7")]
	public void ParseGameDetails_EmptyDocument_ReturnsNull()
	{
		BggXmlParser.ParseGameDetails(XDocument.Parse("<items/>"), 13).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "183UC7")]
	public void ParseGameDetails_ReadsNameAndPlayerCounts()
	{
		var doc = XDocument.Parse("""
			<items><item id="13">
			  <name type="primary" value="Catan"/>
			  <minplayers value="3"/><maxplayers value="4"/>
			</item></items>
			""");

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.Name.ShouldBe("Catan");
		details.MinPlayers.ShouldBe(3);
		details.MaxPlayers.ShouldBe(4);
	}

	[Fact]
	[Trait("AC", "183UC8")]
	public void ParseExpansionLinks_IgnoresInboundLinks()
	{
		var doc = XDocument.Parse("""
			<items><item id="13">
			  <link type="boardgameexpansion" id="100" value="Seafarers"/>
			  <link type="boardgameexpansion" id="200" value="Base Game" inbound="true"/>
			</item></items>
			""");

		var links = BggXmlParser.ParseExpansionLinks(doc);

		links.ShouldHaveSingleItem().Name.ShouldBe("Seafarers");
	}

	[Fact]
	[Trait("AC", "190UC1")]
	public void ParseGameDetails_BestVotesTieBetweenFourAndFive_HoldsBoth()
	{
		var doc = XDocument.Parse(ThingWithPolls(
			NumPlayersPoll(20, ("3", 2), ("4", 9), ("5", 9), ("6", 1))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.BestPlayerCounts.ShouldBe(["4", "5"]);
		(details.BestPlayerCountMin, details.BestPlayerCountMax).ShouldBe((4, 5));
	}

	[Fact]
	[Trait("AC", "190UC2")]
	public void ParseGameDetails_FewerThanTenVotes_HoldsNoBestCounts()
	{
		var doc = XDocument.Parse(ThingWithPolls(NumPlayersPoll(9, ("4", 6), ("5", 1))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.BestPlayerCounts.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "190UC2")]
	public void ParseGameDetails_NoBestVote_HoldsNoBestCounts()
	{
		var doc = XDocument.Parse(ThingWithPolls(NumPlayersPoll(20, ("4", 0), ("5", 0))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.BestPlayerCounts.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "190UC3")]
	public void ParseGameDetails_LastRowHasTheMostBestVotes_HoldsThatRowAsMoreThan()
	{
		var doc = XDocument.Parse(ThingWithPolls(NumPlayersPoll(30, ("6", 3), ("7", 4), ("8+", 15))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.BestPlayerCounts.ShouldBe(["8+"]);
	}

	[Fact]
	[Trait("AC", "190UC4")]
	public void ParseGameDetails_AgeEightHasTheMostVotes_HoldsCommunityAgeEight()
	{
		var doc = XDocument.Parse(ThingWithPolls(PlayerAgePoll(30, ("6", 2), ("8", 18), ("10", 7), ("21 and up", 3))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.CommunityAge.ShouldBe(8);
	}

	[Fact]
	[Trait("AC", "190UC5")]
	public void ParseGameDetails_AgePollWithNoVotes_HoldsNoCommunityAge()
	{
		var doc = XDocument.Parse(ThingWithPolls(PlayerAgePoll(0, ("6", 0), ("8", 0))));

		var details = BggXmlParser.ParseGameDetails(doc, 13);

		details.ShouldNotBeNull();
		details.CommunityAge.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "190UC5")]
	public void ParseGameDetails_NoAgePoll_HoldsNoCommunityAge()
	{
		var details = BggXmlParser.ParseGameDetails(XDocument.Parse(ThingWithPolls("")), 13);

		details.ShouldNotBeNull();
		details.CommunityAge.ShouldBeNull();
	}

	private static string ThingWithPolls(string polls) =>
		$"""<items><item type="boardgame" id="13"><name type="primary" value="Catan"/>{polls}</item></items>""";

	private static string NumPlayersPoll(int totalVotes, params (string Players, int Best)[] rows) =>
		$"""<poll name="suggested_numplayers" title="User Suggested Number of Players" totalvotes="{totalVotes}">{string.Concat(rows.Select(r =>
			$"""<results numplayers="{r.Players}"><result value="Best" numvotes="{r.Best}"/><result value="Recommended" numvotes="0"/><result value="Not Recommended" numvotes="0"/></results>"""))}</poll>""";

	private static string PlayerAgePoll(int totalVotes, params (string Age, int Votes)[] answers) =>
		$"""<poll name="suggested_playerage" title="User Suggested Player Age" totalvotes="{totalVotes}"><results>{string.Concat(answers.Select(a =>
			$"""<result value="{a.Age}" numvotes="{a.Votes}"/>"""))}</results></poll>""";
}