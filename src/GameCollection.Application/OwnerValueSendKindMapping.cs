using GameCollection.Application.Abstractions;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Application;

internal static class OwnerValueSendKindMapping
{
	public static OwnerValueKind ToDomain(this OwnerValueSendKind kind) => kind switch
	{
		OwnerValueSendKind.Rating => OwnerValueKind.Rating,
		OwnerValueSendKind.Weight => OwnerValueKind.Weight,
		OwnerValueSendKind.Age => OwnerValueKind.Age,
		_ => throw new ArgumentOutOfRangeException(nameof(kind))
	};
}