using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using Jobs.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Jobs.Application.Commands;

public class RunBggOwnerImportCommandHandler : IRequestHandler<RunBggOwnerImportCommand, BggOwnerImportResult>
{
	public static readonly TimeSpan PauseBetweenGames = TimeSpan.FromSeconds(2);

	private readonly IMediator _mediator;
	private readonly IBggOwnerValuesReader _reader;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<RunBggOwnerImportCommandHandler> _logger;

	public RunBggOwnerImportCommandHandler(
		IMediator mediator,
		IBggOwnerValuesReader reader,
		TimeProvider timeProvider,
		ILogger<RunBggOwnerImportCommandHandler> logger)
	{
		_mediator = mediator;
		_reader = reader;
		_timeProvider = timeProvider;
		_logger = logger;
	}

	public async Task<BggOwnerImportResult> Handle(RunBggOwnerImportCommand command, CancellationToken cancellationToken)
	{
		var candidates = await _mediator.Send(
			new GetOwnerImportCandidatesQuery(_timeProvider.GetUtcNow().UtcDateTime, command.GameId),
			cancellationToken);

		var imported = 0;
		var failed = 0;
		foreach (var (candidate, index) in candidates.Select((candidate, index) => (candidate, index)))
		{
			if (index > 0)
				await Task.Delay(PauseBetweenGames, _timeProvider, cancellationToken);

			var outcome = await ImportAsync(candidate, cancellationToken);
			if (outcome == ImportOutcome.Imported)
				imported++;
			else if (outcome == ImportOutcome.Unreadable)
				failed++;
			else
				break;
		}

		_logger.LogInformation("BGG owner import finished: {Imported} imported, {Failed} failed.", imported, failed);
		return new BggOwnerImportResult(imported, failed);
	}

	private async Task<ImportOutcome> ImportAsync(OwnerImportCandidateDto candidate, CancellationToken cancellationToken)
	{
		OwnerValuesDto values;
		try
		{
			values = await _reader.ReadAsync(candidate.BggId, candidate.BggCollId, cancellationToken);
		}
		catch (BggOwnerValuesUnreadableException ex)
		{
			// One bad answer skips only that game, and the next game is still read
			_logger.LogWarning(ex, "BGG owner values of BGG game {BggId} could not be read.", candidate.BggId);
			return ImportOutcome.Unreadable;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// A login or session failure would repeat for every game, so the run ends and the next run tries again
			_logger.LogWarning(ex, "BGG owner import stopped at BGG game {BggId}.", candidate.BggId);
			return ImportOutcome.Stopped;
		}

		await _mediator.Send(
			new ImportOwnerValuesCommand(candidate.GameId, values, _timeProvider.GetUtcNow().UtcDateTime),
			cancellationToken);
		return ImportOutcome.Imported;
	}

	private enum ImportOutcome
	{
		Imported,
		Unreadable,
		Stopped,
	}
}
