namespace Jobs.Application.Models;

public sealed record BggLiveTestResult(
	Guid RunId,
	int BggId,
	string GameName,
	long CollectionItemId,
	IReadOnlyList<long> RemovedCollectionItemIds,
	IReadOnlyList<Guid> RequestIds);