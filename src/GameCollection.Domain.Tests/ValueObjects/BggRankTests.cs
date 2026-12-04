using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.ValueObjects;

public sealed class BggRankTests
{
	[Fact]
	public void Constructor_RejectsBelowTheLowerBound()
	{
		Should.Throw<ArgumentException>(() => new BggRank(0));
	}

	[Fact]
	public void Constructor_AcceptsTheLowerBound()
	{
		new BggRank(1).Value.ShouldBe(1);
	}
}