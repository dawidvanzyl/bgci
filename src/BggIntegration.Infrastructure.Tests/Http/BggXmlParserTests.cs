using BggIntegration.Infrastructure.Http;
using Shouldly;
using System.Xml.Linq;
using Xunit;

namespace BggIntegration.Infrastructure.Tests.Http;

public sealed class BggXmlParserTests
{
	[Fact]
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
	public void ParseGameDetails_EmptyDocument_ReturnsNull()
	{
		BggXmlParser.ParseGameDetails(XDocument.Parse("<items/>"), 13).ShouldBeNull();
	}

	[Fact]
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
}