using GameCollection.Application.Abstractions;
using GameCollection.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests;

public sealed class OwnerValueSendKindMappingTests
{
	[Fact]
	[Trait("AC", "194UC4")]
	public void ToDomain_EveryMemberOfTheSendKind_MapsToTheDomainMemberOfTheSameName()
	{
		foreach (var kind in Enum.GetValues<OwnerValueSendKind>())
		{
			kind.ToDomain().ToString().ShouldBe(kind.ToString());
		}
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void Kinds_TheTwoEnums_HaveTheSameMembers()
	{
		Enum.GetNames<OwnerValueSendKind>().ShouldBe(Enum.GetNames<OwnerValueKind>());
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void ToDomain_UnknownMember_Throws()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => ((OwnerValueSendKind)99).ToDomain());
	}
}
