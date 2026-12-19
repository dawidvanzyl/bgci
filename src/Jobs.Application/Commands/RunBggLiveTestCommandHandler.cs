using Jobs.Application.Abstractions;
using Jobs.Application.LiveTest;
using Jobs.Application.Models;
using MediatR;
using System.Text.Json;

namespace Jobs.Application.Commands;

public class RunBggLiveTestCommandHandler : IRequestHandler<RunBggLiveTestCommand, BggLiveTestResult>
{
	public const string JobType = "BGG live test";

	private const string _testAccount = "test";
	private const int _bggId = 3179;
	private const int _listings = 6;
	private const int _confirmingListings = 3;

	private static readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan _runLimit = TimeSpan.FromMinutes(20);
	private static readonly TimeSpan _cleanupLimit = TimeSpan.FromMinutes(8);

	private readonly IBggTestWriteQueue _queue;
	private readonly IBggWriteRequestRepository _requests;
	private readonly IBggTestCollectionReader _reader;
	private readonly IBggTestAccount _account;
	private readonly ILiveWritableGames _games;
	private readonly IBggLiveTestLog _log;
	private readonly IBggSecretRedactor _redactor;
	private readonly TimeProvider _timeProvider;

	public RunBggLiveTestCommandHandler(
		IBggTestWriteQueue queue,
		IBggWriteRequestRepository requests,
		IBggTestCollectionReader reader,
		IBggTestAccount account,
		ILiveWritableGames games,
		IBggLiveTestLog log,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_queue = queue;
		_requests = requests;
		_reader = reader;
		_account = account;
		_games = games;
		_log = log;
		_redactor = redactor;
		_timeProvider = timeProvider;
	}

	public async Task<BggLiveTestResult> Handle(RunBggLiveTestCommand command, CancellationToken cancellationToken)
	{
		var startedAt = _timeProvider.GetUtcNow();
		var run = new BggLiveTestRun();

		var game = CheckGuards(run);
		if (game is not null)
		{
			await RunAsync(run, game, cancellationToken);
			await CleanUpAfterAsync(run, game, cancellationToken);
		}

		return await FinishAsync(run, game, startedAt, cancellationToken);
	}

	private LiveTestGame? CheckGuards(BggLiveTestRun run)
	{
		var refusal = _account.RefusalReason();
		if (refusal is not null)
		{
			run.Refusal = $"The live BGG write test refuses to run: {refusal}";
			return null;
		}

		var game = _games.Find(_bggId);
		if (game is null || !game.LiveWritable)
		{
			run.Refusal = $"The live BGG write test refuses to run: the game data set has no liveWritable entry with id {_bggId}.";
			return null;
		}

		return game;
	}

	private async Task RunAsync(BggLiveTestRun run, LiveTestGame game, CancellationToken cancellationToken)
	{
		using var limit = new CancellationTokenSource(_runLimit, _timeProvider);
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
		try
		{
			await CleanUpBeforeAsync(run, game, linked.Token);
			await AddAndRemoveAsync(run, game, linked.Token);
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			run.Failures.Add(Classify(ex, run.Phase));
		}
	}

	private async Task CleanUpBeforeAsync(BggLiveTestRun run, LiveTestGame game, CancellationToken cancellationToken)
	{
		run.Phase = BggLiveTestSteps.Cleanup;
		await RemoveAllAsync(run, await _reader.ListCollectionItemIdsAsync(_bggId, cancellationToken), cancellationToken);
		if (!await WaitUntilAsync(listed => listed.Count == 0, cancellationToken))
			throw Fail(BggLiveTestSteps.Cleanup, BggLiveTestFailureKind.StillListed, $"{game.Name} is still listed after the cleanup before the add.");
	}

	private async Task AddAndRemoveAsync(BggLiveTestRun run, LiveTestGame game, CancellationToken cancellationToken)
	{
		run.Phase = BggLiveTestSteps.Add;
		run.AddSent = true;
		var addRequestId = await QueueAsync(run, _queue.QueueAddAsync(_bggId, game.Name, cancellationToken));
		run.AddRequestId = addRequestId;
		var added = await WaitForSentAsync(run, addRequestId, cancellationToken);
		var collectionItemId = added.CollectionItemId
			?? throw Fail(BggLiveTestSteps.Add, BggLiveTestFailureKind.WriteRefused, "The add request finished without a collection item id.");
		run.AddedCollectionItemId = collectionItemId;

		if (!await WaitUntilAsync(listed => listed.Contains(collectionItemId), cancellationToken))
			throw Fail(BggLiveTestSteps.Lookup, BggLiveTestFailureKind.LookupFailed, $"{game.Name} was not listed after the add.");

		run.Phase = BggLiveTestSteps.Rating;
		await RateAndReadBackAsync(run, collectionItemId, 7.5m, cancellationToken);
		await RateAndReadBackAsync(run, collectionItemId, null, cancellationToken);

		run.Phase = BggLiveTestSteps.WeightVote;
		await VoteAndReadBackAsync(run, 3, cancellationToken);
		await VoteAndReadBackAsync(run, null, cancellationToken);

		run.Phase = BggLiveTestSteps.AgeVote;
		await AgeVotesAsync(run, cancellationToken);

		run.Phase = BggLiveTestSteps.Remove;
		await RemoveAsync(run, collectionItemId, cancellationToken);
		if (!await WaitUntilAsync(listed => listed.Count == 0, cancellationToken))
			throw Fail(BggLiveTestSteps.Remove, BggLiveTestFailureKind.StillListed, $"{game.Name} is still listed after the remove.");

		run.ConfirmedGone = true;
	}

	private async Task RateAndReadBackAsync(BggLiveTestRun run, long collectionItemId, decimal? rating, CancellationToken cancellationToken)
	{
		var requestId = await QueueAsync(run, _queue.QueueRatingAsync(_bggId, collectionItemId, rating, cancellationToken));
		await WaitForSentAsync(run, requestId, cancellationToken);

		var readBack = await _reader.ReadRatingAsync(collectionItemId, cancellationToken);
		if (readBack != rating)
		{
			var expected = rating is { } value ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "empty";
			var actual = readBack is { } found ? found.ToString(System.Globalization.CultureInfo.InvariantCulture) : "empty";
			throw Fail(BggLiveTestSteps.Rating, BggLiveTestFailureKind.WriteRefused, $"The rating read back is {actual}, not {expected}.");
		}
	}

	private async Task VoteAndReadBackAsync(BggLiveTestRun run, int? weightVote, CancellationToken cancellationToken)
	{
		run.WeightVoteQueued = true;
		run.WeightVoteCleared = false;
		var requestId = await QueueAsync(run, _queue.QueueWeightVoteAsync(_bggId, weightVote, cancellationToken));
		run.WeightVoteRequestIds.Add(requestId);
		await WaitForSentAsync(run, requestId, cancellationToken);

		var readBack = await _reader.ReadWeightVoteAsync(_bggId, cancellationToken);
		if (readBack != weightVote)
		{
			var expected = weightVote is { } value ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "empty";
			var actual = readBack is { } found ? found.ToString(System.Globalization.CultureInfo.InvariantCulture) : "empty";
			throw Fail(BggLiveTestSteps.WeightVote, BggLiveTestFailureKind.WriteRefused, $"The weight vote read back is {actual}, not {expected}.");
		}

		run.WeightVoteCleared = weightVote is null;
	}

	private async Task AgeVotesAsync(BggLiveTestRun run, CancellationToken cancellationToken)
	{
		const int maximumAge = 14;
		run.AgeVoteStarted = true;
		run.AgePollCleaned = false;
		await _reader.PrepareMaximumAgeAsync(_bggId, maximumAge, cancellationToken);
		await ExpectAgeVotesAsync(null, maximumAge, cancellationToken);

		await QueueAgeAndReadBackAsync(run, 10, 10, maximumAge, cancellationToken);
		await QueueAgeAndReadBackAsync(run, null, null, maximumAge, cancellationToken);

		await _reader.ClearAgePollAsync(_bggId, cancellationToken);
		await ExpectAgeVotesAsync(null, null, cancellationToken);
		run.AgePollCleaned = true;
	}

	private async Task QueueAgeAndReadBackAsync(BggLiveTestRun run, int? ageVote, int? expectedMinimum, int? expectedMaximum, CancellationToken cancellationToken)
	{
		var requestId = await QueueAsync(run, _queue.QueueAgeVoteAsync(_bggId, ageVote, cancellationToken));
		run.AgeVoteRequestIds.Add(requestId);
		await WaitForSentAsync(run, requestId, cancellationToken);
		await ExpectAgeVotesAsync(expectedMinimum, expectedMaximum, cancellationToken);
	}

	private async Task ExpectAgeVotesAsync(int? expectedMinimum, int? expectedMaximum, CancellationToken cancellationToken)
	{
		var (minimum, maximum) = await _reader.ReadAgeVotesAsync(_bggId, cancellationToken);
		if (minimum != expectedMinimum || maximum != expectedMaximum)
		{
			throw Fail(
				BggLiveTestSteps.AgeVote,
				BggLiveTestFailureKind.WriteRefused,
				$"The age votes read back are {AgeText(minimum)}/{AgeText(maximum)}, not {AgeText(expectedMinimum)}/{AgeText(expectedMaximum)}.");
		}
	}

	private static string AgeText(int? age) =>
		age is { } value ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "empty";

	private async Task ClearLeftAgeVoteAsync(BggLiveTestRun run, CancellationToken cancellationToken)
	{
		try
		{
			foreach (var requestId in run.AgeVoteRequestIds.ToList())
				await _queue.CancelAgeVoteAsync(requestId, cancellationToken);

			await _reader.ClearAgePollAsync(_bggId, cancellationToken);
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			run.Failures.Add(Classify(ex, BggLiveTestSteps.AgeVote));
		}
	}

	private async Task ClearLeftWeightVoteAsync(BggLiveTestRun run, CancellationToken cancellationToken)
	{
		try
		{
			foreach (var requestId in run.WeightVoteRequestIds.ToList())
				await _queue.CancelWeightVoteAsync(requestId, cancellationToken);

			await VoteAndReadBackAsync(run, null, cancellationToken);
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			run.Failures.Add(Classify(ex, run.Phase));
		}
	}

	private async Task CleanUpAfterAsync(BggLiveTestRun run, LiveTestGame game, CancellationToken cancellationToken)
	{
		if (run.LoginFailedBeforeAdd)
			return;

		using var limit = new CancellationTokenSource(_cleanupLimit, _timeProvider);
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
		run.Phase = BggLiveTestSteps.Cleanup;
		try
		{
			if (run.WeightVoteQueued && !run.WeightVoteCleared)
				await ClearLeftWeightVoteAsync(run, linked.Token);

			if (run.AgeVoteStarted && !run.AgePollCleaned)
				await ClearLeftAgeVoteAsync(run, linked.Token);

			if (run.AddRequestId is { } addRequestId)
				await _queue.CancelAsync(addRequestId, linked.Token);

			// A confirmed remove already proved the listing is empty, so no extra read is needed.
			if (run.AddSent && !run.ConfirmedGone)
			{
				var failure = await SweepForLateListingAsync(run, game, linked.Token);
				if (failure is not null)
					run.Failures.Add(failure);
			}
			else if (!run.ConfirmedGone)
			{
				await RemoveListedOnceAsync(run, linked.Token);
			}
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			run.Failures.Add(Classify(ex, run.Phase));
		}
	}

	// BGG can list an added item late, so an empty listing does not end the sweep.
	private async Task<BggLiveTestFailure?> SweepForLateListingAsync(BggLiveTestRun run, LiveTestGame game, CancellationToken cancellationToken)
	{
		IReadOnlyList<long> last = [];
		for (var listing = 1; listing <= _listings; listing++)
		{
			if (listing > 1)
				await Task.Delay(_pollInterval, _timeProvider, cancellationToken);

			last = await _reader.ListCollectionItemIdsAsync(_bggId, cancellationToken);
			await RemoveAllAsync(run, last, cancellationToken);
		}

		if (last.Count == 0)
			return null;

		for (var confirming = 1; confirming <= _confirmingListings; confirming++)
		{
			await Task.Delay(_pollInterval, _timeProvider, cancellationToken);
			var listed = await _reader.ListCollectionItemIdsAsync(_bggId, cancellationToken);
			if (listed.Count == 0)
				return null;

			await RemoveAllAsync(run, listed, cancellationToken);
		}

		return new BggLiveTestFailure(BggLiveTestSteps.Cleanup, BggLiveTestFailureKind.StillListed, $"{game.Name} was still listed after the cleanup.");
	}

	private async Task<BggLiveTestFailure?> RemoveListedOnceAsync(BggLiveTestRun run, CancellationToken cancellationToken)
	{
		await RemoveAllAsync(run, await _reader.ListCollectionItemIdsAsync(_bggId, cancellationToken), cancellationToken);
		return null;
	}

	private async Task RemoveAllAsync(BggLiveTestRun run, IReadOnlyList<long> collectionItemIds, CancellationToken cancellationToken)
	{
		foreach (var collectionItemId in collectionItemIds.Where(id => !run.Removed.Contains(id)).ToList())
			await RemoveAsync(run, collectionItemId, cancellationToken);
	}

	private async Task RemoveAsync(BggLiveTestRun run, long collectionItemId, CancellationToken cancellationToken)
	{
		run.Removed.Add(collectionItemId);
		var requestId = await QueueAsync(run, _queue.QueueRemoveAsync(_bggId, collectionItemId, cancellationToken));
		await WaitForSentAsync(run, requestId, cancellationToken);
	}

	private static async Task<Guid> QueueAsync(BggLiveTestRun run, Task<Guid> queued)
	{
		var requestId = await queued;
		run.RequestIds.Add(requestId);
		return requestId;
	}

	private async Task<BggWriteRequest> WaitForSentAsync(BggLiveTestRun run, Guid requestId, CancellationToken cancellationToken)
	{
		while (true)
		{
			var request = await _requests.GetAsync(requestId, cancellationToken)
				?? throw new BggLiveTestStepFailedException(BggLiveTestFailureClassifier.ClassifyMissingRequest(requestId, run.Phase));

			switch (request.Status)
			{
				case BggWriteRequestStatus.Sent:
					return request;
				case BggWriteRequestStatus.Failed:
					var error = await _requests.GetErrorAsync(requestId, cancellationToken) ?? "The job failed without a recorded error.";
					throw new BggLiveTestStepFailedException(BggLiveTestFailureClassifier.ClassifyJobError(error, run.Phase));
				case BggWriteRequestStatus.Cancelled:
					throw new BggLiveTestStepFailedException(BggLiveTestFailureClassifier.ClassifyJobError("The request was cancelled.", run.Phase));
			}

			await Task.Delay(_pollInterval, _timeProvider, cancellationToken);
		}
	}

	private async Task<bool> WaitUntilAsync(Func<IReadOnlyList<long>, bool> reached, CancellationToken cancellationToken)
	{
		for (var listing = 1; listing <= _listings; listing++)
		{
			if (listing > 1)
				await Task.Delay(_pollInterval, _timeProvider, cancellationToken);

			if (reached(await _reader.ListCollectionItemIdsAsync(_bggId, cancellationToken)))
				return true;
		}

		return false;
	}

	private async Task<BggLiveTestResult> FinishAsync(BggLiveTestRun run, LiveTestGame? game, DateTimeOffset startedAt, CancellationToken cancellationToken)
	{
		var message = run.Message is { } failure ? _redactor.Redact(failure) : null;
		var payload = JsonSerializer.Serialize(new { runId = run.Id, bggId = _bggId, requestIds = run.RequestIds });
		await _log.RecordAsync(
			new BggLiveTestRecord(JobType, _testAccount, payload, message is null ? "passed" : null, message, startedAt, _timeProvider.GetUtcNow()),
			cancellationToken);

		return run.Failed
			? throw new BggLiveTestFailedException(_redactor.Redact($"{DescribeRun(run)}: {run.Message}"))
			: new BggLiveTestResult(run.Id, _bggId, game!.Name, run.AddedCollectionItemId!.Value, run.Removed.ToList(), run.RequestIds.ToList());
	}

	private static string DescribeRun(BggLiveTestRun run)
	{
		var parts = new List<string> { $"Run {run.Id}", $"BGG id {_bggId}" };
		if (run.Failures.Count > 0)
			parts.Add($"step {run.Failures[0].Step}");

		if (run.RequestIds.Count > 0)
			parts.Add($"write requests {string.Join(", ", run.RequestIds)}");

		long[] added = run.AddedCollectionItemId is { } addedId ? [addedId] : [];
		var collectionItemIds = added.Union(run.Removed).ToList();
		if (collectionItemIds.Count > 0)
			parts.Add($"collection items {string.Join(", ", collectionItemIds)}");

		return string.Join(", ", parts);
	}

	private static BggLiveTestStepFailedException Fail(string step, BggLiveTestFailureKind kind, string detail) =>
		new(new BggLiveTestFailure(step, kind, detail));

	private static BggLiveTestFailure Classify(Exception exception, string phase) => exception switch
	{
		BggLiveTestStepFailedException step => step.Failure,
		BggTestReadException read => BggLiveTestFailureClassifier.ClassifyRead(read, phase),
		OperationCanceledException => BggLiveTestFailureClassifier.ClassifyCancelled(phase),
		_ => BggLiveTestFailureClassifier.ClassifyUnexpected(exception, phase)
	};
}