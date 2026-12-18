using GameCollection.Application.Commands;
using GameCollection.Application.Queries;
using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;
using System.Globalization;

namespace Jobs.Application.Commands;

public class RunBggRatingCommandHandler : IRequestHandler<RunBggRatingCommand, BggJobRun>
{
	public const string JobType = "BGG rating";

	private readonly IBggWriteRequestRepository _requests;
	private readonly IBggCollectionWriter _writer;
	private readonly IMediator _mediator;
	private readonly IBggSecretRedactor _redactor;
	private readonly TimeProvider _timeProvider;

	public RunBggRatingCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IMediator mediator,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_requests = requests;
		_writer = writer;
		_mediator = mediator;
		_redactor = redactor;
		_timeProvider = timeProvider;
	}

	public async Task<BggJobRun> Handle(RunBggRatingCommand command, CancellationToken cancellationToken)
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
			return BggJobRun.Finished(started is { } attempts
				? await SendAsync(request, attempts, startedAt, cancellationToken)
				: BggWriteResults.Of(request, "request no longer pending"));
		}
		catch (Exception ex) when (!IsCancelled(ex, cancellationToken))
		{
			var failure = BggWriteCompletions.Failed(request, JobType, ex.Message, started ?? request.Attempts, startedAt, _timeProvider.GetUtcNow());
			if (BggJobPolicy.IsFinalAttempt(command.RetryCount) || ex is BggFinalAttemptException)
				await _requests.CompleteAsync(failure, cancellationToken);
			else
				await _requests.LogAttemptAsync(failure, cancellationToken);

			throw BggWriteFailures.Wrap(request, started ?? (request.Attempts + 1), ex, _redactor);
		}
	}

	private async Task<BggWriteJobResult> SendAsync(BggWriteRequest request, int attempts, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		if (request.GameId is { } gameId)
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
		}

		var collectionItemId = request.CollectionItemId
			?? await _writer.FindCollectionItemIdAsync(request.Account, request.BggId, cancellationToken)
			?? throw new InvalidOperationException($"BGG has no collection item for bggId {request.BggId}.");

		await _writer.SetRatingAsync(request.Account, collectionItemId, request.Rating, cancellationToken);

		if (request.GameId is { } ratedGameId)
			await _mediator.Send(new MarkOwnerRatingSentCommand(ratedGameId, request.Id), cancellationToken);

		var result = request.Rating is { } rating ? string.Create(CultureInfo.InvariantCulture, $"rating {rating} sent") : "rating cleared";
		await _requests.CompleteAsync(
			BggWriteCompletions.Sent(request, JobType, collectionItemId, result, attempts, startedAt, _timeProvider.GetUtcNow()),
			cancellationToken);
		return BggWriteResults.Of(request, result, collectionItemId);
	}

	private static bool IsCancelled(Exception exception, CancellationToken cancellationToken) =>
		exception is OperationCanceledException && cancellationToken.IsCancellationRequested;
}
