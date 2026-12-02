using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;

namespace Jobs.Application.Commands;

public class RunBggRemoveCommandHandler : IRequestHandler<RunBggRemoveCommand, BggJobRun>
{
	public const string JobType = "BGG remove";

	private readonly IBggWriteRequestRepository _requests;
	private readonly IBggCollectionWriter _writer;
	private readonly IBggSecretRedactor _redactor;
	private readonly TimeProvider _timeProvider;

	public RunBggRemoveCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_requests = requests;
		_writer = writer;
		_redactor = redactor;
		_timeProvider = timeProvider;
	}

	public async Task<BggJobRun> Handle(RunBggRemoveCommand command, CancellationToken cancellationToken)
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

			return BggJobRun.Finished(await RemoveAsync(request, attempts, startedAt, cancellationToken));
		}
		catch (Exception ex) when (!IsCancelled(ex, cancellationToken))
		{
			if (BggJobPolicy.IsFinalAttempt(command.RetryCount) || ex is BggFinalAttemptException)
			{
				await _requests.CompleteAsync(
					BggWriteCompletions.Failed(request, JobType, ex.Message, started ?? request.Attempts, startedAt, _timeProvider.GetUtcNow()),
					cancellationToken);
			}

			throw BggWriteFailures.Wrap(request, started ?? (request.Attempts + 1), ex, _redactor);
		}
	}

	private async Task<BggWriteJobResult> RemoveAsync(BggWriteRequest request, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		var listedItemId = await _writer.FindCollectionItemIdAsync(request.Account, request.BggId, cancellationToken);
		if (listedItemId is null)
			return await CompleteSentAsync(request, request.CollectionItemId, "already gone from the BGG collection", attempts, startedAt, cancellationToken);

		var collectionItemId = request.CollectionItemId ?? listedItemId.Value;
		await _writer.RemoveAsync(request.Account, collectionItemId, cancellationToken);
		return await CompleteSentAsync(request, collectionItemId, $"removed collection item {collectionItemId}", attempts, startedAt, cancellationToken);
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