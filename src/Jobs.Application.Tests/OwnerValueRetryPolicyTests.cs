using Shouldly;
using Xunit;

namespace Jobs.Application.Tests;

public sealed class OwnerValueRetryPolicyTests
{
	[Fact]
	[Trait("AC", "193UC1")]
	public void NextDelay_EachRetry_IsLongerThanTheOneBeforeAndEndsAtTheSlowInterval()
	{
		var policy = OwnerValueRetryPolicy.Default;

		var first = policy.NextDelay(0);
		var second = policy.NextDelay(1);
		var slow = policy.NextDelay(2);

		first.ShouldBeLessThan(second);
		second.ShouldBeLessThan(slow);
		policy.NextDelay(3).ShouldBe(slow);
		policy.NextDelay(500).ShouldBe(slow);
	}

	[Fact]
	[Trait("AC", "193UC1")]
	public void NextDelay_ConfiguredDelays_AreUsedInOrder()
	{
		var policy = new OwnerValueRetryPolicy([TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)], TimeSpan.FromSeconds(30));

		policy.NextDelay(0).ShouldBe(TimeSpan.FromSeconds(1));
		policy.NextDelay(1).ShouldBe(TimeSpan.FromSeconds(2));
		policy.NextDelay(2).ShouldBe(TimeSpan.FromSeconds(30));
	}

	[Fact]
	[Trait("AC", "193UC1")]
	public void Constructor_DelaysThatDoNotGrow_AreRefused()
	{
		Should.Throw<ArgumentException>(() => new OwnerValueRetryPolicy([TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5)], TimeSpan.FromHours(1)));
		Should.Throw<ArgumentException>(() => new OwnerValueRetryPolicy([TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(2)], TimeSpan.FromHours(1)));
	}

	[Fact]
	[Trait("AC", "193UC1")]
	public void Constructor_SlowIntervalNotAboveTheLastDelay_IsRefused()
	{
		Should.Throw<ArgumentException>(() => new OwnerValueRetryPolicy([TimeSpan.FromSeconds(5)], TimeSpan.FromSeconds(5)));
	}
}
