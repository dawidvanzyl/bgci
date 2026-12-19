using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;
using System.Globalization;

namespace Jobs.Application.Commands;

public class RunBggAgeVoteCommandHandler : IRequestHandler<RunBggAgeVoteCommand, BggJobRun>
{
	public const string JobType = "BGG age vote";

	private readonly IBggCollectionWriter _writer;
	private readonly IBggWriteRequestRepository _requests;
	private readonly TimeProvider _timeProvider;
	private readonly OwnerValueSendFlow _flow;

	public RunBggAgeVoteCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IMediator mediator,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_writer = writer;
		_requests = requests;
		_timeProvider = timeProvider;
		_flow = new OwnerValueSendFlow(JobType, requests, mediator, redactor, timeProvider, SendAsync);
	}

	public Task<BggJobRun> Handle(RunBggAgeVoteCommand command, CancellationToken cancellationToken) =>
		_flow.RunAsync(command.RequestId, command.RetryCount, cancellationToken);

	private async Task<OwnerValueSent> SendAsync(BggWriteRequest request, CancellationToken cancellationToken)
	{
		var (maximumAgeRead, keep) = request.MaximumAgeRead
			? (true, request.KeptMaximumAge)
			: await _requests.CarryKeptMaximumAgeAsync(request.Id, CancellationToken.None);

		string result;
		if (request.AgeVote is { } age)
		{
			await _writer.SetAgeVoteAsync(request.Account, request.BggId, age, keep, cancellationToken);
			result = keep is { } kept
				? string.Create(CultureInfo.InvariantCulture, $"age vote {age} sent, maximum age {kept} kept")
				: string.Create(CultureInfo.InvariantCulture, $"age vote {age} sent");
		}
		else
		{
			if (!maximumAgeRead)
			{
				var read = await _writer.ReadMaximumAgeAsync(request.Account, request.BggId, cancellationToken);
				keep = await _requests.RecordKeptMaximumAgeAsync(request.Id, read, _timeProvider.GetUtcNow(), CancellationToken.None);
			}

			await _writer.ClearAgeVoteAsync(request.Account, request.BggId, keep, cancellationToken);
			result = keep is { } kept
				? string.Create(CultureInfo.InvariantCulture, $"age vote cleared, maximum age {kept} kept")
				: "age vote cleared";
		}

		return new OwnerValueSent(null, result, keep);
	}
}
