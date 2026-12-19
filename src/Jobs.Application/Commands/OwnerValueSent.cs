namespace Jobs.Application.Commands;

internal sealed record OwnerValueSent(long? CollectionItemId, string Result, int? KeptMaximumAge = null);