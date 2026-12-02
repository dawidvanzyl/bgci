namespace Jobs.Application.Models;

public sealed record BggWriteJobResult(
	Guid RequestId,
	string? Kind,
	Guid? GameId,
	int? BggId,
	string? Name,
	long? CollectionItemId,
	string? Account,
	string Outcome);