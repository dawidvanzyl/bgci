using Jobs.Application.Abstractions;
using Jobs.Application.Models;
using MediatR;
using System.Globalization;

namespace Jobs.Application.Commands;

public class RunBggRatingCommandHandler : IRequestHandler<RunBggRatingCommand, BggJobRun>
{
	public const string JobType = "BGG rating";

	private readonly IBggCollectionWriter _writer;
	private readonly OwnerValueSendFlow _flow;

	public RunBggRatingCommandHandler(
		IBggWriteRequestRepository requests,
		IBggCollectionWriter writer,
		IMediator mediator,
		IBggSecretRedactor redactor,
		TimeProvider timeProvider)
	{
		_writer = writer;
		_flow = new OwnerValueSendFlow(JobType, requests, mediator, redactor, timeProvider, SendAsync);
	}

	public Task<BggJobRun> Handle(RunBggRatingCommand command, CancellationToken cancellationToken) =>
		_flow.RunAsync(command.RequestId, command.RetryCount, cancellationToken);

	private async Task<OwnerValueSent> SendAsync(BggWriteRequest request, CancellationToken cancellationToken)
	{
		var collectionItemId = request.CollectionItemId
			?? await _writer.FindCollectionItemIdAsync(request.Account, request.BggId, cancellationToken)
			?? throw new InvalidOperationException($"BGG has no collection item for bggId {request.BggId}.");

		await _writer.SetRatingAsync(request.Account, collectionItemId, request.Rating, cancellationToken);

		var result = request.Rating is { } rating ? string.Create(CultureInfo.InvariantCulture, $"rating {rating} sent") : "rating cleared";
		return new OwnerValueSent(collectionItemId, result);
	}
}
