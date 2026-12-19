namespace GameCollection.Domain.ValueObjects;

public abstract record OwnerValueSendSnapshot(Guid? RequestId, OwnerValueSendState? State);

public sealed record RatingSendSnapshot(decimal? Rating, decimal? KnownOnBgg, Guid? RequestId, OwnerValueSendState? State)
	: OwnerValueSendSnapshot(RequestId, State);

public sealed record WeightSendSnapshot(int? WeightVote, int? KnownOnBgg, Guid? RequestId, OwnerValueSendState? State)
	: OwnerValueSendSnapshot(RequestId, State);
