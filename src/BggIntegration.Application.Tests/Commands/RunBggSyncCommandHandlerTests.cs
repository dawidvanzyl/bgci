using BggIntegration.Application.Commands;
using BggIntegration.Application.Exceptions;
using BggIntegration.Application.Models;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using BggIntegration.Testing;
using BggIntegration.Testing.Factories;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using System.Linq.Expressions;
using Xunit;

namespace BggIntegration.Application.Tests.Commands;

public sealed class RunBggSyncCommandHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private readonly BggIntegrationTestContext _context;
	private readonly List<BggSyncRunRecord> _runs;

	public RunBggSyncCommandHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasLocalGames();
		_context.Services.HasPendingRemoves();
		_context.Clients.HasCollection();
		_context.Clients.HasExpansionCollection();
		_runs = _context.Services.CaptureSyncRuns();
	}

	[Fact]
	[Trait("AC", "141UC1")]
	public async Task Handle_GameOnlyOnBggAndSentGameOnlyStored_AddsTheOneAndRemovesTheOther()
	{
		var gone = CollectedGameDtoFactory.Create(bggId: 102);
		_context.Services.HasLocalGames(gone);
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 101));
		HasDetails([101]);

		await RunAsync();

		VerifyAdded(101, Times.Once());
		VerifyDeleted(gone.Id, Times.Once());
	}

	[Fact]
	[Trait("AC", "141UC1")]
	public async Task Handle_ExpansionOnlyOnBgg_AddsItUnderItsStoredParent()
	{
		var parent = CollectedGameDtoFactory.Create(bggId: 300);
		_context.Services.HasLocalGames(parent);
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 300));
		_context.Clients.HasExpansionCollection(BggCollectionItemFactory.Create(bggId: 301));
		HasDetails([301], parentBggId: 300);

		await RunAsync();

		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<AddGameFromBggCommand>(c => c.BggId == 301 && c.ParentGameId == parent.Id && c.SkipBggWrite), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "143UC3")]
	public async Task Handle_GameOnlyOnBgg_AddsItWithItsRatingCountAndRank()
	{
		_context.Services.HasLocalGames();
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201));
		_context.Clients.HasGameDetails(BggGameDetailsFactory.Create(bggId: 201, ratingCount: 52900, rank: 512));

		await RunAsync();

		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<AddGameFromBggCommand>(c => c.BggRatingCount == 52900 && c.BggRank == 512), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[InlineData(BggStatusNames.Pending)]
	[InlineData(BggStatusNames.Failed)]
	[Trait("AC", "114UC1")]
	public async Task Handle_GameNotSentAndMissingFromBgg_IsNotDeletedWhileASentGameIs(string status)
	{
		var unsent = CollectedGameDtoFactory.Create(bggId: 101, bggStatus: status);
		var sent = CollectedGameDtoFactory.Create(bggId: 102, bggStatus: BggStatusNames.Sent);
		_context.Services.HasLocalGames(unsent, sent);

		await RunAsync();

		VerifyDeleted(sent.Id, Times.Once());
		VerifyDeleted(unsent.Id, Times.Never());
	}

	[Fact]
	[Trait("AC", "114UC1")]
	public async Task Handle_Always_ReadsTheLocalGamesBeforeTheBggCollection()
	{
		var calls = RecordCalls();

		await RunAsync();

		calls.IndexOf("local games").ShouldBeLessThan(calls.IndexOf("bgg collection"));
	}

	[Fact]
	[Trait("AC", "114UC2")]
	[Trait("AC", "141UC2")]
	public async Task Handle_PendingRemoveForBaseGameInBgg_IsNotImportedWhileAnotherMissingGameIs()
	{
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201), BggCollectionItemFactory.Create(bggId: 202));
		HasDetails([201, 202]);
		_context.Services.HasPendingRemoves(201);

		await RunAsync();

		VerifyAdded(202, Times.Once());
		VerifyAdded(201, Times.Never());
	}

	[Fact]
	[Trait("AC", "114UC2")]
	[Trait("AC", "141UC2")]
	public async Task Handle_PendingRemoveForExpansionInBgg_IsNotImportedWhileAnotherMissingExpansionIs()
	{
		var parent = CollectedGameDtoFactory.Create(bggId: 300);
		_context.Services.HasLocalGames(parent);
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 300));
		_context.Clients.HasExpansionCollection(BggCollectionItemFactory.Create(bggId: 301), BggCollectionItemFactory.Create(bggId: 302));
		HasDetails([301, 302], parentBggId: 300);
		_context.Services.HasPendingRemoves(301);

		await RunAsync();

		VerifyAdded(302, Times.Once());
		VerifyAdded(301, Times.Never());
	}

	[Fact]
	[Trait("AC", "114UC2")]
	public async Task Handle_Always_ReadsThePendingRemovesAfterTheLocalGamesAndBeforeTheBggCollection()
	{
		var calls = RecordCalls();

		await RunAsync();

		calls.IndexOf("pending removes").ShouldBeGreaterThan(calls.IndexOf("local games"));
		calls.IndexOf("pending removes").ShouldBeLessThan(calls.IndexOf("bgg collection"));
	}

	[Fact]
	[Trait("AC", "114UC3")]
	public async Task Handle_SentGameMissingFromBgg_DeletesItWithoutWritingToBgg()
	{
		var sent = CollectedGameDtoFactory.Create(bggId: 401);
		_context.Services.HasLocalGames(sent);

		await RunAsync();

		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<DeleteGameCommand>(c => c.Id == sent.Id && c.SkipBggWrite), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "114UC4")]
	public async Task Handle_FailedGameNowInBgg_SendsNoCommandForIt()
	{
		var failed = CollectedGameDtoFactory.Create(bggId: 501, bggStatus: BggStatusNames.Failed);
		_context.Services.HasLocalGames(failed);
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 501));

		await RunAsync();

		VerifyNoChange();
		var mediator = _context.Services.MediatorMock;
		mediator.Verify(m => m.Send(It.IsAny<MarkGameBggSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		mediator.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Theory]
	[InlineData("No answer from BGG.")]
	[InlineData("BGG did not answer in time.")]
	[InlineData("BGG answered with status 503.")]
	[InlineData("BGG answered with status 429.")]
	[Trait("AC", "141UC5")]
	public async Task Handle_BggUnavailableOnTheCollectionRead_StopsBeforeAnyChangeAndRethrows(string message)
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 102));
		var unavailable = Unavailable(message);
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(unavailable);

		var thrown = await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		thrown.ShouldBeSameAs(unavailable);
		VerifyNoChange();
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Stopped);
		run.Error.ShouldBe($"BGG was unavailable: {message}");
	}

	[Fact]
	[Trait("AC", "141UC5")]
	public async Task Handle_BggUnavailableAfterTheFirstAdd_KeepsThatAddAndDeletesNothing()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 102));
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201), BggCollectionItemFactory.Create(bggId: 202));
		HasDetails([201]);
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsAsync(202, It.IsAny<CancellationToken>()))
			.ThrowsAsync(Unavailable("No answer from BGG."));

		await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		VerifyAdded(201, Times.Once());
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<DeleteGameCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Stopped);
		run.Added.ShouldBe(1);
	}

	[Theory]
	[InlineData(BggSyncTrigger.Manual)]
	[InlineData(BggSyncTrigger.Scheduled)]
	[Trait("AC", "141UC6")]
	public async Task Handle_RunThatSucceeds_RecordsOneRunWithItsCountsTriggerAndTimes(BggSyncTrigger trigger)
	{
		var startedAt = _context.Time.GetUtcNow();
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 102), CollectedGameDtoFactory.Create(bggId: 103));
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201));
		HasDetails([201]);
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<AddGameFromBggCommand>(), It.IsAny<CancellationToken>()))
			.Callback(() => _context.Time.Advance(TimeSpan.FromSeconds(7)));

		await RunAsync(trigger, TestContext.Current.CancellationToken);

		var run = _runs.ShouldHaveSingleItem();
		run.JobType.ShouldBe("BGG sync");
		run.Account.ShouldBe("owner");
		run.Trigger.ShouldBe(trigger);
		run.Added.ShouldBe(1);
		run.Removed.ShouldBe(2);
		run.FailedBggIds.ShouldBeEmpty();
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
		run.Error.ShouldBeNull();
		run.StartedAt.ShouldBe(startedAt);
		run.EndedAt.ShouldBe(startedAt.AddSeconds(7));
	}

	[Fact]
	[Trait("AC", "141UC6")]
	public async Task Handle_GamesThatCannotBeReadOrRemoved_AreSkippedAndListedInTheRecord()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 102));
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201), BggCollectionItemFactory.Create(bggId: 202));
		HasDetails([202]);
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<DeleteGameCommand>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("locked"));

		await RunAsync();

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
		run.Added.ShouldBe(1);
		run.Removed.ShouldBe(0);
		run.FailedBggIds.ShouldBe([201, 102]);
	}

	[Fact]
	[Trait("AC", "141UC6")]
	public async Task Handle_FailureThatIsNotAnOutage_RecordsAFailedRunAndRethrows()
	{
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("BGG answered 401."));

		await Should.ThrowAsync<InvalidOperationException>(RunAsync);

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Error.ShouldBe("BGG answered 401.");
	}

	[Fact]
	[Trait("AC", "141UC6")]
	public async Task Handle_CancelledRun_RecordsAStoppedRun()
	{
		using var cancellation = new CancellationTokenSource();
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.Callback(cancellation.Cancel)
			.ThrowsAsync(new OperationCanceledException());

		await Should.ThrowAsync<OperationCanceledException>(() => RunAsync(BggSyncTrigger.Manual, cancellation.Token));

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Stopped);
		run.Error.ShouldBe("The jobs service stopped during the run.");
	}

	[Fact]
	[Trait("AC", "141UC6")]
	public async Task Handle_NoUsername_RecordsAFailedRunWithoutCallingBgg()
	{
		_context.BggUsername = string.Empty;

		await RunAsync();

		_context.Clients.BggClientMock.Invocations.ShouldBeEmpty();
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Error.ShouldBe("No BGG username is configured.");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	[Trait("AC", "145UC1")]
	public async Task Handle_CollectionReadThatCannotBeUsed_RecordsACollectionReadFailure(bool expansions)
	{
		var error = new InvalidOperationException("Data at the root level is invalid.");
		Expression<Func<IBggClient, Task<IReadOnlyList<BggCollectionItem>>>> read = expansions
			? c => c.GetExpansionCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())
			: c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>());
		_context.Clients.BggClientMock.Setup(read).ThrowsAsync(error);

		var thrown = await Should.ThrowAsync<InvalidOperationException>(RunAsync);

		thrown.ShouldBeSameAs(error);
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Failure.ShouldBe(BggRunFailure.CollectionRead);
		run.Error.ShouldBe(error.Message);
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_FailureAfterTheCollectionReads_RecordsNoFailureKind()
	{
		_context.Clients.HasCollection(BggCollectionItemFactory.Create(bggId: 201), BggCollectionItemFactory.Create(bggId: 201));

		await Should.ThrowAsync<ArgumentException>(RunAsync);

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Failure.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_BggUnavailable_RecordsThatBggWasUnavailable()
	{
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(Unavailable("No answer from BGG."));

		await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		_runs.ShouldHaveSingleItem().Failure.ShouldBe(BggRunFailure.BggUnavailable);
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_CancelledRun_RecordsThatTheJobsServiceStopped()
	{
		using var cancellation = new CancellationTokenSource();
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.Callback(cancellation.Cancel)
			.ThrowsAsync(new OperationCanceledException());

		await Should.ThrowAsync<OperationCanceledException>(() => RunAsync(BggSyncTrigger.Manual, cancellation.Token));

		_runs.ShouldHaveSingleItem().Failure.ShouldBe(BggRunFailure.JobsServiceStopped);
	}

	private Task RunAsync() => RunAsync(BggSyncTrigger.Manual, TestContext.Current.CancellationToken);

	private Task RunAsync(BggSyncTrigger trigger, CancellationToken cancellationToken) =>
		_context.ServiceProvider.GetRequiredService<RunBggSyncCommandHandler>()
			.Handle(new RunBggSyncCommand(trigger), cancellationToken);

	private static BggUnavailableException Unavailable(string message) => new(message, new HttpRequestException(message));

	private List<string> RecordCalls()
	{
		var calls = new List<string>();
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()))
			.Callback(() => calls.Add("local games"))
			.ReturnsAsync([]);
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<GetPendingBggRemovesQuery>(), It.IsAny<CancellationToken>()))
			.Callback(() => calls.Add("pending removes"))
			.ReturnsAsync([]);
		_context.Clients.BggClientMock
			.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.Callback(() => calls.Add("bgg collection"))
			.ReturnsAsync([]);
		return calls;
	}

	private void HasDetails(int[] bggIds, int? parentBggId = null)
	{
		_context.Clients.HasGameDetails(bggIds
			.Select(bggId => BggGameDetailsFactory.Create(bggId: bggId) with
			{
				ParentBggIds = parentBggId.HasValue ? [parentBggId.Value] : []
			})
			.ToArray());
	}

	private void VerifyAdded(int bggId, Times times)
	{
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<AddGameFromBggCommand>(c => c.BggId == bggId), It.IsAny<CancellationToken>()), times);
	}

	private void VerifyDeleted(Guid id, Times times)
	{
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<DeleteGameCommand>(c => c.Id == id), It.IsAny<CancellationToken>()), times);
	}

	private void VerifyNoChange()
	{
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<AddGameFromBggCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<DeleteGameCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}
}