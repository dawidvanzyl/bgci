using GameCollection.Application.Abstractions;
using Jobs.Application.Models;

namespace Jobs.Application;

public static class BggWriteKindMapping
{
	public static OwnerValueSendKind ToSendKind(this BggWriteKind kind) => kind switch
	{
		BggWriteKind.Rating => OwnerValueSendKind.Rating,
		BggWriteKind.Weight => OwnerValueSendKind.Weight,
		BggWriteKind.Age => OwnerValueSendKind.Age,
		_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind is not an owner value.")
	};
}