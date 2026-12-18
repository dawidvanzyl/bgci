using GameCollection.Application.Commands;
using GameCollection.Application.Queries;
using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Jobs.Application.Commands;

public class RunBggAddCommandHandler : IRequestHandler<RunBggAddCommand, BggJobRun>
{
	public const string JobType = "BGG add";

	private readonly IBggWriteRequestRepository _requests;
	private readonly IBggCollectionWriter _writer;
	private readonly IMediator _mediator;
	private readonly IBggSecretRedactor _redactor;
	private readonly IBggOwnerImportQueue _ownerImportQueue;
	private readonly ILogger<RunBggAddCommandHandler> _logger;
	private readonly TimeProvider _timeProvider;

	public RunBggAddCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IMediator mediator,
		IBggSecretRedactor redactor,
		IBggOwnerImportQueue ownerImportQueue,
		TimeProvider timeProvider,
		ILogger<RunBggAddCommandHandler> logger)
	{
		_requests = requests;
		_writer = writer;
		_mediator = mediator;
		_redactor = redactor;
		_ownerImportQueue = ownerImportQueue;
		_logger = logger;
		_timeProvider = timeProvider;
	}

	public async Task<BggJobRun> Handle(RunBggAddCommand command, CancellationToken cancellationToken)
	{
		var request = await _requests.GetAsync(command.RequestId, cancellationToken);
		if (request is null)
			return BggJobRun.Finished(BggWriteResults.RequestNotFound(command.RequestId));

		if (request.Status is BggWriteRequestStatus.Sent)
			return BggJobRun.Finished(BggWriteResults.Of(request, "request already sent"));

		if (request.Status is BggWriteRequestStatus.Cancelled)
			return BggJobRun.Finished(BggWriteResults.Of(request, "request cancelled"));

		if (await _requests.HasUnfinishedEarlierRequestAsync(request.Id, cancellationToken))
			return BggJobRun.Waiting();

		var startedAt = _timeProvider.GetUtcNow();
		int? started = null;
		try
		{
			started = await _requests.StartAttemptAsync(request.Id, startedAt, cancellationToken);
			if (started is not { } attempts)
				return BggJobRun.Finished(BggWriteResults.Of(request, "request no longer pending"));

			var result = request.GameId is { } gameId
				? await AddGameAsync(request, gameId, attempts, startedAt, cancellationToken)
				: await AddWithoutGameAsync(request, attempts, startedAt, cancellationToken);
			return BggJobRun.Finished(result);
		}
		catch (Exception ex) when (!IsCancelled(ex, cancellationToken))
		{
			if (BggJobPolicy.IsFinalAttempt(command.RetryCount) || ex is BggFinalAttemptException)
				await RecordFailureAsync(request, ex.Message, started ?? request.Attempts, startedAt, cancellationToken);

			throw BggWriteFailures.Wrap(request, started ?? (request.Attempts + 1), ex, _redactor);
		}
	}

	private async Task<BggWriteJobResult> AddGameAsync(BggWriteRequest request, Guid gameId, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		var game = await _mediator.Send(new GetGameByIdQuery(gameId), cancellationToken);
		if (game is null)
		{
			const string outcome = "game no longer in the collection";
			await _requests.CompleteAsync(
				BggWriteCompletions.Cancelled(request, JobType, outcome, attempts, startedAt, _timeProvider.GetUtcNow()),
				cancellationToken);
			return BggWriteResults.Of(request, outcome);
		}

		if (game.BggStatus == "sent")
			return await CompleteSentAsync(request, null, "game already sent", attempts, startedAt, cancellationToken);

		var existingItemId = await _writer.FindCollectionItemIdAsync(request.Account, request.BggId, cancellationToken);
		if (existingItemId is not null)
		{
			await _mediator.Send(new MarkGameBggSentCommand(gameId, existingItemId.Value), cancellationToken);
			var alreadyThere = await CompleteSentAsync(request, existingItemId, $"already in the BGG collection as item {existingItemId}", attempts, startedAt, cancellationToken);
			await QueueOwnerImportAsync(gameId, cancellationToken);
			return alreadyThere;
		}

		var collectionItemId = await _writer.AddAsync(request.Account, request.BggId, request.Name, cancellationToken);
		await _mediator.Send(new MarkGameBggSentCommand(gameId, collectionItemId), cancellationToken);
		var added = await CompleteSentAsync(request, collectionItemId, $"added as collection item {collectionItemId}", attempts, startedAt, cancellationToken);
		await QueueOwnerImportAsync(gameId, cancellationToken);
		return added;
	}

	private async Task QueueOwnerImportAsync(Guid gameId, CancellationToken cancellationToken)
	{
		try
		{
			await _ownerImportQueue.QueueImportAsync(gameId, cancellationToken);
		}
		catch (Exception ex) when (!IsCancelled(ex, cancellationToken))
		{
			// The add is already sent and completed, and the nightly run imports a game that missed its queue
			_logger.LogWarning(ex, "The owner import of game {GameId} could not be queued.", gameId);
		}
	}

	private async Task<BggWriteJobResult> AddWithoutGameAsync(BggWriteRequest request, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		var existingItemId = await _writer.FindCollectionItemIdAsync(request.Account, request.BggId, cancellationToken);
		if (existingItemId is not null)
			return await CompleteSentAsync(request, existingItemId, $"already in the BGG collection as item {existingItemId}", attempts, startedAt, cancellationToken);

		var collectionItemId = await _writer.AddAsync(request.Account, request.BggId, request.Name, cancellationToken);
		return await CompleteSentAsync(request, collectionItemId, $"added as collection item {collectionItemId}", attempts, startedAt, cancellationToken);
	}

	private async Task RecordFailureAsync(BggWriteRequest request, string error, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		if (request.GameId is { } gameId)
			await _mediator.Send(new MarkGameBggFailedCommand(gameId), cancellationToken);

		await _requests.CompleteAsync(
			BggWriteCompletions.Failed(request, JobType, error, attempts, startedAt, _timeProvider.GetUtcNow()),
			cancellationToken);
	}

	private async Task<BggWriteJobResult> CompleteSentAsync(BggWriteRequest request, long? collectionItemId, string outcome, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		await _requests.CompleteAsync(
			BggWriteCompletions.Sent(request, JobType, collectionItemId, outcome, attempts, startedAt, _timeProvider.GetUtcNow()),
			cancellationToken);
		return BggWriteResults.Of(request, outcome, collectionItemId);
	}

	private static bool IsCancelled(Exception exception, CancellationToken cancellationToken) =>
		exception is OperationCanceledException && cancellationToken.IsCancellationRequested;
}