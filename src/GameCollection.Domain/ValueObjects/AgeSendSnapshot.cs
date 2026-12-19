namespace GameCollection.Domain.ValueObjects;

public sealed record AgeSendSnapshot(int? AgeVote, int? KnownOnBgg, Guid? RequestId, OwnerValueSendState? State)
	: OwnerValueSendSnapshot(RequestId, State);
