namespace GameCollection.Domain.ValueObjects;

public sealed record RatingSendSnapshot(decimal? Rating, decimal? KnownOnBgg, Guid? RequestId, OwnerValueSendState? State)
	: OwnerValueSendSnapshot(RequestId, State);