namespace GameCollection.Domain.ValueObjects;

public sealed record WeightSendSnapshot(int? WeightVote, int? KnownOnBgg, Guid? RequestId, OwnerValueSendState? State)
	: OwnerValueSendSnapshot(RequestId, State);