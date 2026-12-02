using Jobs.Application.Abstractions;
using Jobs.Application.Models;

namespace Jobs.Application.Commands;

internal static class BggWriteFailures
{
	// A final-attempt failure keeps its type, because the retry policy stops on it.
	public static Exception Wrap(BggWriteRequest request, int attempt, Exception error, IBggSecretRedactor redactor)
	{
		var message = redactor.Redact(Describe(request, attempt, error.Message));
		return error is BggFinalAttemptException
			? new BggFinalAttemptException(message, error)
			: new BggWriteAttemptException(message, error);
	}

	private static string Describe(BggWriteRequest request, int attempt, string error)
	{
		var game = request.GameId is { } gameId ? $"game {gameId}, " : string.Empty;
		var item = request.CollectionItemId is { } itemId ? $", collection item {itemId}" : string.Empty;
		return $"Write request {request.Id} ({game}BGG id {request.BggId}{item}) failed on attempt {attempt}: {error}";
	}
}