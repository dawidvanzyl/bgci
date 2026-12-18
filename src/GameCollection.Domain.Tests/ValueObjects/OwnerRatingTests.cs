using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.ValueObjects;

public sealed class OwnerRatingTests
{
	[Theory]
	[Trait("AC", "192UC1")]
	[InlineData("1")]
	[InlineData("4.5")]
	[InlineData("10")]
	public void Constructor_RatingInSteps_HoldsIt(string value)
	{
		var rating = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

		new OwnerRating(rating).Value.ShouldBe(rating);
	}

	[Theory]
	[Trait("AC", "192UC2")]
	[InlineData("0")]
	[InlineData("0.5")]
	[InlineData("7.3")]
	[InlineData("10.5")]
	[InlineData("11")]
	public void Constructor_RatingNotInSteps_Throws(string value)
	{
		var rating = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerRating(rating));
	}
}
