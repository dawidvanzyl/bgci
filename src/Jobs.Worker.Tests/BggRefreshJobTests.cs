using BggIntegration.Application.Commands;
using BggIntegration.Application.Exceptions;
using Jobs.Application;
using Jobs.Application.Commands;
using Jobs.Worker.Jobs;
using MediatR;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Worker.Tests;

public sealed class BggRefreshJobTests : IDisposable
{
	private readonly Mock<IMediator> _mediator = new();
	private readonly RunningJobs _runningJobs = new(new FakeTimeProvider());
	private readonly BggCallLock _bggCalls = new();

	public void Dispose() => _bggCalls.Dispose();

	[Fact]
	[Trait("AC", "142UC10")]
	public async Task RunAsync_BggUnavailable_PropagatesItSoThatTheJobIsRetried()
	{
		var unavailable = new BggUnavailableException("No answer from BGG.", new HttpRequestException());
		RefreshThrows(unavailable);

		var thrown = await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		thrown.ShouldBeSameAs(unavailable);
	}

	[Fact]
	[Trait("AC", "142UC10")]
	public async Task RunAsync_AnyOtherFailure_IsFinalSoThatTheJobIsNotRetried()
	{
		var failure = new InvalidOperationException("BGG answered 401.");
		RefreshThrows(failure);

		var thrown = await Should.ThrowAsync<BggFinalAttemptException>(RunAsync);

		thrown.InnerException.ShouldBeSameAs(failure);
	}

	[Fact]
	[Trait("AC", "183UC22")]
	public async Task RunAsync_BggCallLockTaken_WaitsToRunTheRefresh()
	{
		var other = await _bggCalls.EnterAsync(TestContext.Current.CancellationToken);

		var run = RunAsync();

		run.IsCompleted.ShouldBeFalse();
		_mediator.Invocations.ShouldBeEmpty();
		other.Dispose();
		await run;
		_mediator.Verify(m => m.Send(It.IsAny<RunBggRefreshCommand>(), It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task RunAsync_Normally_ImportsTheOwnerValuesThenRefreshes()
	{
		var order = new List<string>();
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggOwnerImportCommand>(), It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("import"))
			.ReturnsAsync(new BggOwnerImportResult(0, 0));
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRefreshCommand>(), It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("refresh"))
			.Returns(Task.CompletedTask);

		await RunAsync();

		order.ShouldBe(["import", "refresh"]);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task RunAsync_ImportEndedWithFailures_StillRunsTheRefresh()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggOwnerImportCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new BggOwnerImportResult(0, 3));

		await RunAsync();

		_mediator.Verify(m => m.Send(It.IsAny<RunBggRefreshCommand>(), It.IsAny<CancellationToken>()), Times.Once);
	}

	private void RefreshThrows(Exception error) =>
		_mediator
			.Setup(m => m.Send(It.IsAny<RunBggRefreshCommand>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(error);

	private Task RunAsync() =>
		new BggRefreshJob(_mediator.Object, _runningJobs, _bggCalls)
			.RunAsync(null, TestContext.Current.CancellationToken);
}