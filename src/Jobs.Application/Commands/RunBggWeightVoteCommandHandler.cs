using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;
using System.Globalization;

namespace Jobs.Application.Commands;

public class RunBggWeightVoteCommandHandler : IRequestHandler<RunBggWeightVoteCommand, BggJobRun>
{
	public const string JobType = "BGG weight vote";

	private readonly IBggCollectionWriter _writer;
	private readonly OwnerValueSendFlow _flow;

	public RunBggWeightVoteCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IMediator mediator,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_writer = writer;
		_flow = new OwnerValueSendFlow(JobType, requests, mediator, redactor, timeProvider, SendAsync);
	}

	public Task<BggJobRun> Handle(RunBggWeightVoteCommand command, CancellationToken cancellationToken) =>
		_flow.RunAsync(command.RequestId, command.RetryCount, cancellationToken);

	private async Task<OwnerValueSent> SendAsync(BggWriteRequest request, CancellationToken cancellationToken)
	{
		await _writer.SetWeightVoteAsync(request.Account, request.BggId, request.WeightVote, cancellationToken);

		var result = request.WeightVote is { } vote ? string.Create(CultureInfo.InvariantCulture, $"weight vote {vote} sent") : "weight vote cleared";
		return new OwnerValueSent(null, result);
	}
}
