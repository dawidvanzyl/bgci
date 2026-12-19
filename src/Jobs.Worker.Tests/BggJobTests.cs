using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Worker.Jobs;
using MediatR;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Worker.Tests;

public sealed class BggJobTests
{
	private readonly Mock<IMediator> _mediator = new();
	private readonly RunningJobs _runningJobs = new(new FakeTimeProvider());

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task RunAsync_WeightVoteWaitsForAnEarlierRequest_ThrowsTheWaitException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggWeightVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Waiting());

		await Should.ThrowAsync<WaitForEarlierRequestException>(
			() => new BggWeightVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task RunAsync_WeightVoteWaitsForBgg_ThrowsTheWaitForBggException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggWeightVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.WaitingForBgg());

		await Should.ThrowAsync<WaitForBggException>(
			() => new BggWeightVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task RunAsync_WeightVoteFinishes_ReturnsTheResult()
	{
		var voted = Result("weight vote");
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggWeightVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Finished(voted));

		(await new BggWeightVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None)).ShouldBeSameAs(voted);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task RunAsync_AgeVoteWaitsForAnEarlierRequest_ThrowsTheWaitException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggAgeVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Waiting());

		await Should.ThrowAsync<WaitForEarlierRequestException>(
			() => new BggAgeVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task RunAsync_AgeVoteWaitsForBgg_ThrowsTheWaitForBggException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggAgeVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.WaitingForBgg());

		await Should.ThrowAsync<WaitForBggException>(
			() => new BggAgeVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task RunAsync_AgeVoteFinishes_ReturnsTheResult()
	{
		var voted = Result("age vote");
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggAgeVoteCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Finished(voted));

		(await new BggAgeVoteJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None)).ShouldBeSameAs(voted);
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task RunAsync_AddWaitsForAnEarlierRequest_ThrowsTheWaitException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggAddCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Waiting());

		await Should.ThrowAsync<WaitForEarlierRequestException>(
			() => new BggAddJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task RunAsync_RemoveWaitsForAnEarlierRequest_ThrowsTheWaitException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRemoveCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Waiting());

		await Should.ThrowAsync<WaitForEarlierRequestException>(
			() => new BggRemoveJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task RunAsync_RatingWaitsForAnEarlierRequest_ThrowsTheWaitException()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRatingCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Waiting());

		await Should.ThrowAsync<WaitForEarlierRequestException>(
			() => new BggRatingJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task RunAsync_RatingFinishes_ReturnsTheResult()
	{
		var rated = Result("rating");
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRatingCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Finished(rated));

		(await new BggRatingJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None)).ShouldBeSameAs(rated);
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task RunAsync_BothJobsFinish_ReturnWithoutThrowing()
	{
		var added = Result("add");
		var removed = Result("remove");
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggAddCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Finished(added));
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRemoveCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(BggJobRun.Finished(removed));

		(await new BggAddJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None)).ShouldBeSameAs(added);
		(await new BggRemoveJob(_mediator.Object, _runningJobs).RunAsync(Guid.NewGuid(), null, CancellationToken.None)).ShouldBeSameAs(removed);
	}

	private static BggWriteJobResult Result(string kind) =>
		new(Guid.NewGuid(), kind, Guid.NewGuid(), 13, "Catan", 555, "owner", "done");
}