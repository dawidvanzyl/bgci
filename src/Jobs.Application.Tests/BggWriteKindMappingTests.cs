using GameCollection.Application.Abstractions;
using Jobs.Application.Models;
using Shouldly;
using Xunit;

namespace Jobs.Application.Tests;

public sealed class BggWriteKindMappingTests
{
	[Theory]
	[Trait("AC", "194UC4")]
	[InlineData(BggWriteKind.Rating, OwnerValueSendKind.Rating)]
	[InlineData(BggWriteKind.Weight, OwnerValueSendKind.Weight)]
	public void ToSendKind_OwnerValueKinds_MapToTheSendKindOfTheSameName(BggWriteKind kind, OwnerValueSendKind expected)
	{
		kind.ToSendKind().ShouldBe(expected);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void ToSendKind_Age_MapsToTheAgeSendKind()
	{
		BggWriteKind.Age.ToSendKind().ShouldBe(OwnerValueSendKind.Age);
	}

	[Theory]
	[Trait("AC", "194UC4")]
	[InlineData(BggWriteKind.Add)]
	[InlineData(BggWriteKind.Remove)]
	public void ToSendKind_CollectionKinds_Throw(BggWriteKind kind)
	{
		Should.Throw<ArgumentOutOfRangeException>(() => kind.ToSendKind());
	}
}