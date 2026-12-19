using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.ValueObjects;

public sealed class OwnerAgeVoteTests
{
	[Theory]
	[Trait("AC", "195UC1")]
	[InlineData(2)]
	[InlineData(8)]
	[InlineData(21)]
	public void Constructor_AgeBggAllows_HoldsIt(int value)
	{
		new OwnerAgeVote(value).Value.ShouldBe(value);
	}

	[Theory]
	[Trait("AC", "195UC2")]
	[InlineData(7)]
	[InlineData(0)]
	[InlineData(22)]
	[InlineData(-1)]
	public void Constructor_AgeBggDoesNotAllow_Throws(int value)
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerAgeVote(value));
	}
}
