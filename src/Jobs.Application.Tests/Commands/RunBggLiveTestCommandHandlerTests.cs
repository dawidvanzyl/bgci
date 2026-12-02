using Jobs.Application.Commands;
using Jobs.Application.LiveTest;
using Jobs.Application.Models;
using Jobs.Testing;
using Jobs.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace Jobs.Application.Tests.Commands;

public sealed class RunBggLiveTestCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private const int _bggId = 3179;
	private const long _leftoverItemId = 900;
	private const long _addedItemId = 555;

	private readonly JobsTestContext _context;
	private readonly RunBggLiveTestCommandHandler _handler;
	private readonly Guid _addRequestId = Guid.NewGuid();
	private readonly Guid _leftoverRemoveId = Guid.NewGuid();
	private readonly Guid _addedRemoveId = Guid.NewGuid();

	public RunBggLiveTestCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggLiveTestCommandHandler>();
		_context.Services.LiveWritableGameIs(new LiveTestGame(_bggId, "Action Test", true));
		_context.Services.TestQueueReturns(
			_addRequestId,
			new Dictionary<long, Guid> { [_leftoverItemId] = _leftoverRemoveId, [_addedItemId] = _addedRemoveId });
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestAdd(id: _addRequestId, status: BggWriteRequestStatus.Sent) with { CollectionItemId = _addedItemId });
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _leftoverRemoveId, collectionItemId: _leftoverItemId));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _addedRemoveId, collectionItemId: _addedItemId));
	}

	[Fact]
	[Trait("AC", "136UC8")]
	public async Task Handle_AddLookupAndRemoveSucceed_ReturnsTheSummaryOfTheRun()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		var result = await RunToTheEndAsync();

		result.RunId.ShouldBe(LoggedRunId());
		result.BggId.ShouldBe(_bggId);
		result.GameName.ShouldBe("Action Test");
		result.CollectionItemId.ShouldBe(_addedItemId);
		result.RemovedCollectionItemIds.ShouldBe([_leftoverItemId, _addedItemId]);
		result.RequestIds.ShouldBe([_leftoverRemoveId, _addRequestId, _addedRemoveId]);
	}

	[Fact]
	[Trait("AC", "136UC9")]
	public async Task Handle_AddedItemNeverListed_FailureNamesTheStepAndTheIdsUsed()
	{
		_context.Services.TestCollectionLists();

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}, step collection item id lookup, write requests {_addRequestId}, collection items {_addedItemId}: "
			+ "BGG live write failed at step 'collection item id lookup': LookupFailed. Action Test was not listed after the add.");
	}

	[Fact]
	[Trait("AC", "136UC9")]
	public async Task Handle_RemoveFails_FailureNamesEveryRequestAndItemSoFar()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		RemoveOfTheAddedItemFails("BGG remove failed with status 500: Boom");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}, step remove, write requests {_leftoverRemoveId}, {_addRequestId}, {_addedRemoveId}, "
			+ $"collection items {_addedItemId}, {_leftoverItemId}: "
			+ "BGG live write failed at step 'remove': Outage. BGG remove failed with status 500: Boom");
	}

	[Fact]
	[Trait("AC", "136UC10")]
	public async Task Handle_AccountRefused_FailureNamesTheRunAndTheReason()
	{
		_context.Services.TestAccountRefuses("these settings are missing: BGG_TEST_PASSWORD.");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}: The live BGG write test refuses to run: these settings are missing: BGG_TEST_PASSWORD.");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Handle_WriteErrorRepeatsTheAccountValues_NeitherMessageNorLogHoldsOne()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		RemoveOfTheAddedItemFails($"BGG remove failed with status 500: {_context.Secrets.Echoed()}");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		ShouldHoldNoAccountValue(exception.Message);
		ShouldHoldNoAccountValue(_context.Services.LiveTestRecords().ShouldHaveSingleItem().Error!);
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Handle_RefusalNamesTheTestUsername_ThrownMessageMasksIt()
	{
		_context.Services.TestAccountRefuses($"the BGG username '{_context.Secrets.TestUsername}' is not on the list.");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldEndWith("the BGG username '***' is not on the list.");
		ShouldHoldNoAccountValue(exception.Message);
	}

	private void RemoveOfTheAddedItemFails(string error)
	{
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _addedRemoveId, collectionItemId: _addedItemId, status: BggWriteRequestStatus.Failed));
		_context.Repositories.ErrorIs(_addedRemoveId, error);
	}

	private void ShouldHoldNoAccountValue(string text)
	{
		foreach (var value in _context.Secrets.All())
			text.ShouldNotContain(value, Case.Insensitive);
	}

	private Guid LoggedRunId()
	{
		using var payload = JsonDocument.Parse(_context.Services.LiveTestRecords().ShouldHaveSingleItem().Payload);
		return payload.RootElement.GetProperty("runId").GetGuid();
	}

	// Moves the fake clock on while the handler waits between two listings.
	private async Task<BggLiveTestResult> RunToTheEndAsync()
	{
		var run = _handler.Handle(new RunBggLiveTestCommand(), TestContext.Current.CancellationToken);
		for (var step = 0; step < 100 && !run.IsCompleted; step++)
		{
			_context.Time.Advance(TimeSpan.FromSeconds(5));
			await Task.WhenAny(run, Task.Delay(10, TestContext.Current.CancellationToken));
		}

		return await run;
	}
}