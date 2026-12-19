using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.ValueObjects;

public sealed class OwnerWeightVoteTests
{
	[Theory]
	[Trait("AC", "194UC1")]
	[InlineData(1)]
	[InlineData(3)]
	[InlineData(5)]
	public void Constructor_LevelFromOneToFive_HoldsIt(int value)
	{
		new OwnerWeightVote(value).Value.ShouldBe(value);
	}

	[Theory]
	[Trait("AC", "194UC2")]
	[InlineData(0)]
	[InlineData(6)]
	[InlineData(-1)]
	public void Constructor_LevelOutsideOneToFive_Throws(int value)
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new OwnerWeightVote(value));
	}
}
