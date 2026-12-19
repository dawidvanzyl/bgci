using GameCollection.Application.Abstractions;
using GameCollection.Application.Commands;
using GameCollection.Application.Queries;
using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;

namespace Jobs.Application.Commands;

internal sealed record OwnerValueSent(long? CollectionItemId, string Result);

internal sealed class OwnerValueSendFlow
{
	private const string _ownerAccount = "owner";

	private readonly string _jobType;
	private readonly IBggWriteRequestRepository _requests;
	private readonly IMediator _mediator;
	private readonly IBggSecretRedactor _redactor;
	private readonly TimeProvider _timeProvider;
	private readonly Func<BggWriteRequest, CancellationToken, Task<OwnerValueSent>> _send;

	public OwnerValueSendFlow(
		string jobType,
		IBggWriteRequestRepository requests,
		IMediator mediator,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider,
		Func<BggWriteRequest, CancellationToken, Task<OwnerValueSent>> send)
	{
		_jobType = jobType;
		_requests = requests;
		_mediator = mediator;
		_redactor = redactor;
		_timeProvider = timeProvider;
		_send = send;
	}

	public async Task<BggJobRun> RunAsync(Guid requestId, int retryCount, CancellationToken cancellationToken)
	{
		var request = await _requests.GetAsync(requestId, cancellationToken);
		if (request is null)
			return BggJobRun.Finished(BggWriteResults.RequestNotFound(requestId));

		if (request.Status is BggWriteRequestStatus.Sent)
			return BggJobRun.Finished(BggWriteResults.Of(request, "request already sent"));

		if (request.Status is BggWriteRequestStatus.Cancelled)
			return BggJobRun.Finished(BggWriteResults.Of(request, "request cancelled"));

		if (await _requests.HasUnfinishedEarlierRequestAsync(request.Id, cancellationToken))
			return BggJobRun.Waiting();

		var kind = request.Kind.ToSendKind();
		var startedAt = _timeProvider.GetUtcNow();
		int? started = null;
		try
		{
			started = await _requests.StartAttemptAsync(request.Id, startedAt, cancellationToken);
			return BggJobRun.Finished(started is { } attempts
				? await SendAsync(request, kind, attempts, startedAt, cancellationToken)
				: BggWriteResults.Of(request, "request no longer pending"));
		}
		catch (BggWriteUnavailableJobException) when (IsOwnerRequest(request) && !cancellationToken.IsCancellationRequested)
		{
			var unavailable = BggWriteCompletions.Failed(request, _jobType, "BGG unavailable", started ?? request.Attempts, startedAt, _timeProvider.GetUtcNow());
			await _requests.LogAttemptAsync(unavailable, CancellationToken.None);
			await TellGameAsync(request, id => new MarkOwnerValueWaitingCommand(id, request.Id, kind));
			return BggJobRun.WaitingForBgg();
		}
		catch (Exception ex) when (!IsCancelled(ex, cancellationToken))
		{
			var failure = BggWriteCompletions.Failed(request, _jobType, ex.Message, started ?? request.Attempts, startedAt, _timeProvider.GetUtcNow());
			var finalAttempt = BggJobPolicy.IsFinalAttempt(retryCount) || ex is BggFinalAttemptException;
			if (finalAttempt)
				await _requests.CompleteAsync(failure, cancellationToken);
			else
				await _requests.LogAttemptAsync(failure, cancellationToken);

			var attempt = started ?? (request.Attempts + 1);
			if (!IsOwnerRequest(request) || ex is BggFinalAttemptException)
				throw BggWriteFailures.Wrap(request, attempt, ex, _redactor);

			if (finalAttempt)
				await TellGameAsync(request, id => new MarkOwnerValueFailedCommand(id, request.Id, kind));
			else
				await TellGameAsync(request, id => new MarkOwnerValuePendingCommand(id, request.Id, kind));

			throw BggWriteFailures.WrapOwnerValue(request, attempt, ex, _redactor);
		}
	}

	private static bool IsOwnerRequest(BggWriteRequest request) => request.Account == _ownerAccount && request.GameId is not null;

	private async Task TellGameAsync(BggWriteRequest request, Func<Guid, IRequest<bool>> command)
	{
		await _mediator.Send(command(request.GameId!.Value), CancellationToken.None);
	}

	private async Task<BggWriteJobResult> SendAsync(
		BggWriteRequest request,
		OwnerValueSendKind kind,
		int attempts,
		DateTimeOffset startedAt,
		CancellationToken cancellationToken)
	{
		if (request.GameId is { } gameId)
		{
			var game = await _mediator.Send(new GetGameByIdQuery(gameId), cancellationToken);
			if (game is null)
			{
				const string outcome = "game no longer in the collection";
				await _requests.CompleteAsync(
					BggWriteCompletions.Cancelled(request, _jobType, outcome, attempts, startedAt, _timeProvider.GetUtcNow()),
					cancellationToken);
				return BggWriteResults.Of(request, outcome);
			}
		}

		var sent = await _send(request, cancellationToken);

		if (request.GameId is { } sentGameId)
			await _mediator.Send(new MarkOwnerValueSentCommand(sentGameId, request.Id, kind), cancellationToken);

		await _requests.CompleteAsync(
			BggWriteCompletions.Sent(request, _jobType, sent.CollectionItemId, sent.Result, attempts, startedAt, _timeProvider.GetUtcNow()),
			cancellationToken);
		return BggWriteResults.Of(request, sent.Result, sent.CollectionItemId);
	}

	private static bool IsCancelled(Exception exception, CancellationToken cancellationToken) =>
		exception is OperationCanceledException && cancellationToken.IsCancellationRequested;
}
