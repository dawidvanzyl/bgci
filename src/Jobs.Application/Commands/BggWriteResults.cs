using Jobs.Application.Models;

namespace Jobs.Application.Commands;

internal static class BggWriteResults
{
	public static BggWriteJobResult RequestNotFound(Guid requestId) =>
		new(requestId, null, null, null, null, null, null, "request not found");

	public static BggWriteJobResult Of(BggWriteRequest request, string outcome, long? collectionItemId = null) =>
		new(
			request.Id,
			request.Kind.ToString().ToLowerInvariant(),
			request.GameId,
			request.BggId,
			request.Name,
			collectionItemId ?? request.CollectionItemId,
			request.Account,
			outcome);
}