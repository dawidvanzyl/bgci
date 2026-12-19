namespace GameCollection.Domain.ValueObjects;

public abstract record OwnerValueSendSnapshot(Guid? RequestId, OwnerValueSendState? State);