using BggIntegration.Infrastructure.Http;
using Shouldly;
using Xunit;

namespace BggIntegration.Infrastructure.Tests.Http;

public sealed class BggOwnerValuesParserTests
{
	[Theory]
	[InlineData("""{"item":{"collid":7,"rating":8.5}}""")]
	[InlineData("""{"item":{"collid":7,"rating":"8.5"}}""")]
	[Trait("AC", "191UC1")]
	public void ParseRating_RatingOfEightAndAHalf_ReturnsIt(string body)
	{
		BggOwnerValuesParser.ParseRating(body).ShouldBe(8.5m);
	}

	[Fact]
	[Trait("AC", "191UC1")]
	public void ParseRating_RatingWithTwoDecimals_KeepsThem()
	{
		BggOwnerValuesParser.ParseRating("""{"item":{"rating":7.25}}""").ShouldBe(7.25m);
	}

	[Theory]
	[InlineData("""{"item":{"rating":0}}""")]
	[InlineData("""{"item":{"rating":"0"}}""")]
	[InlineData("""{"item":{"rating":null}}""")]
	[InlineData("""{"item":{"rating":"N/A"}}""")]
	[InlineData("""{"item":{"collid":7}}""")]
	[Trait("AC", "191UC2")]
	public void ParseRating_NoRating_ReturnsNull(string body)
	{
		BggOwnerValuesParser.ParseRating(body).ShouldBeNull();
	}

	[Theory]
	[InlineData("""{"item":{"rating":11}}""")]
	[InlineData("""{"item":{"rating":0.5}}""")]
	[InlineData("""{"item":{"rating":"high"}}""")]
	[InlineData("""{"item":{"rating":true}}""")]
	[InlineData("""{"item":{"rating":1e300}}""")]
	[InlineData("""{"message":"nothing"}""")]
	[InlineData("<html>login</html>")]
	[Trait("AC", "191UC2")]
	public void ParseRating_BadAnswer_Throws(string body)
	{
		Should.Throw<BggOwnerValuesReadException>(() => BggOwnerValuesParser.ParseRating(body));
	}

	[Theory]
	[InlineData(844145, 1)]
	[InlineData(844146, 2)]
	[InlineData(844147, 3)]
	[InlineData(844148, 4)]
	[InlineData(844149, 5)]
	[Trait("AC", "191UC3")]
	public void ParseWeightVote_AnswerInAWeightColumn_ReturnsThatLevel(long column, int level)
	{
		BggOwnerValuesParser.ParseWeightVote(Results(Question(Answer(844150, column)))).ShouldBe(level);
	}

	[Fact]
	[Trait("AC", "191UC3")]
	public void ParseWeightVote_AnswerInAnUnknownColumn_Throws()
	{
		Should.Throw<BggOwnerValuesReadException>(
			() => BggOwnerValuesParser.ParseWeightVote(Results(Question(Answer(844150, 999999)))));
	}

	[Fact]
	[Trait("AC", "191UC3")]
	public void ParseWeightVote_IdsAsStrings_ReturnsThatLevel()
	{
		var body = Results(Question("""{"choiceidrow":"844150","choiceidcolumn":"844146"}"""));

		BggOwnerValuesParser.ParseWeightVote(body).ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "191UC4")]
	public void ParseAgeVote_MinimumAndMaximumAnswered_ReturnsTheMinimum()
	{
		var body = Results(Question(Answer(68233, 68227)), Question(Answer(68246, 68242)));

		BggOwnerValuesParser.ParseAgeVote(body).ShouldBe(10);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public void ParseMaximumAge_MinimumAndMaximumAnswered_ReturnsTheMaximumAndIgnoresTheMinimum()
	{
		var body = Results(Question(Answer(68233, 68227), Answer(68246, 68242)));

		BggOwnerValuesParser.ParseMaximumAge(body).ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public void ParseMaximumAge_OnlyTheMinimumAnswered_ReturnsNull()
	{
		BggOwnerValuesParser.ParseMaximumAge(Results(Question(Answer(68233, 68227)))).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public void ParseMaximumAge_UnknownColumn_Throws()
	{
		Should.Throw<BggOwnerValuesReadException>(() => BggOwnerValuesParser.ParseMaximumAge(Results(Question(Answer(68246, 999)))));
	}

	[Fact]
	[Trait("AC", "191UC4")]
	public void ParseAgeVote_OnlyTheMaximumAnswered_ReturnsNull()
	{
		BggOwnerValuesParser.ParseAgeVote(Results(Question(Answer(68246, 68242)))).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "191UC5")]
	public void ParseBestPlayerCounts_BestRecommendedAndNotRecommended_ReturnsOnlyTheBestRow()
	{
		var body = Results(PlayerCountQuestion(
			Answer(24628, 24621),
			Answer(24629, 24622),
			Answer(24630, 24623)));

		BggOwnerValuesParser.ParseBestPlayerCounts(body).ShouldBe(["4"]);
	}

	[Fact]
	[Trait("AC", "191UC5")]
	public void ParseBestPlayerCounts_BestOnTheLastRow_KeepsTheRowTextAsItIs()
	{
		var body = Results(PlayerCountQuestion(Answer(24632, 24621), Answer(24628, 24621)));

		BggOwnerValuesParser.ParseBestPlayerCounts(body).ShouldBe(["4", "More than 6"]);
	}

	[Fact]
	[Trait("AC", "191UC5")]
	public void ParseBestPlayerCounts_BestRowNotInThePollRows_Throws()
	{
		var body = Results(PlayerCountQuestion(Answer(99999, 24621)));

		Should.Throw<BggOwnerValuesReadException>(() => BggOwnerValuesParser.ParseBestPlayerCounts(body));
	}

	[Fact]
	[Trait("AC", "191UC5")]
	public void ParseBestPlayerCounts_AnswerInAnUnknownColumn_Throws()
	{
		var body = Results(PlayerCountQuestion(Answer(24628, 999999)));

		Should.Throw<BggOwnerValuesReadException>(() => BggOwnerValuesParser.ParseBestPlayerCounts(body));
	}

	[Fact]
	[Trait("AC", "191UC6")]
	public void ParsePollId_ViewWithAPoll_ReturnsItsId()
	{
		BggOwnerValuesParser.ParsePollId("""{"poll":{"pollid":"31415"}}""").ShouldBe("31415");
	}

	[Theory]
	[InlineData("<html>This action requires you to login</html>")]
	[InlineData("""{"message":"login"}""")]
	[Trait("AC", "191UC6")]
	public void ParsePollId_ViewWithoutAPoll_ThrowsSignedOut(string body)
	{
		Should.Throw<BggOwnerValuesSignedOutException>(() => BggOwnerValuesParser.ParsePollId(body));
	}

	[Theory]
	[InlineData("<html>This action requires you to login</html>")]
	[InlineData("""{"poll":{"pollid":"1"}}""")]
	[InlineData("""{"pollquestions":{}}""")]
	[Trait("AC", "191UC6")]
	public void ParseResults_NoPollQuestionsArray_ThrowsSignedOut(string body)
	{
		Should.Throw<BggOwnerValuesSignedOutException>(() => BggOwnerValuesParser.ParseWeightVote(body));
		Should.Throw<BggOwnerValuesSignedOutException>(() => BggOwnerValuesParser.ParseAgeVote(body));
		Should.Throw<BggOwnerValuesSignedOutException>(() => BggOwnerValuesParser.ParseBestPlayerCounts(body));
	}

	[Fact]
	[Trait("AC", "191UC7")]
	public void ParseResults_NoAnswers_GivesNoVotes()
	{
		var body = Results(PlayerCountQuestion());

		BggOwnerValuesParser.ParseWeightVote(body).ShouldBeNull();
		BggOwnerValuesParser.ParseAgeVote(body).ShouldBeNull();
		BggOwnerValuesParser.ParseBestPlayerCounts(body).ShouldBeEmpty();
	}

	private static string Answer(long row, long column) => $$"""{"choiceidrow":{{row}},"choiceidcolumn":{{column}}}""";

	private static string Question(params string[] answers) =>
		$$$$"""{"results":{"answers":[{{{{string.Join(",", answers)}}}}],"question":{"choicesr":[]}}}""";

	private static string PlayerCountQuestion(params string[] answers) =>
		$$$$"""
		{"results":{"answers":[{{{{string.Join(",", answers)}}}}],"question":{"choicesr":[
		{"choiceid":24625,"choicetext":"1"},
		{"choiceid":24626,"choicetext":"2"},
		{"choiceid":24627,"choicetext":"3"},
		{"choiceid":24628,"choicetext":"4"},
		{"choiceid":24629,"choicetext":"5"},
		{"choiceid":24630,"choicetext":"6"},
		{"choiceid":24632,"choicetext":"More than 6"}]}}}
		""";

	private static string Results(params string[] questions) => $$"""{"pollquestions":[{{string.Join(",", questions)}}]}""";
}