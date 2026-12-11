using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.ValueObjects;

public sealed class BggRatingCountTests
{
	[Fact]
	[Trait("AC", "183UC13")]
	public void Constructor_RejectsBelowTheLowerBound()
	{
		Should.Throw<ArgumentException>(() => new BggRatingCount(-1));
	}

	[Fact]
	[Trait("AC", "183UC13")]
	public void Constructor_AcceptsTheLowerBound()
	{
		new BggRatingCount(0).Value.ShouldBe(0);
	}
}