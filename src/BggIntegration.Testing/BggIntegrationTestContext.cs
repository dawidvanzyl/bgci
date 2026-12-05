using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Models;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using BggIntegration.Testing.Factories;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using MediatR;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace BggIntegration.Testing;

/// <summary>
/// One isolated set of fakes and one service provider per test. Tests configure the mocks,
/// then resolve the system under test from <see cref="ServiceProvider"/>.
/// </summary>
public sealed class BggIntegrationTestContext
{
	public BggIntegrationTestContext(Func<BggIntegrationTestContext, IServiceProvider> serviceProviderFactory)
	{
		ServiceProvider = serviceProviderFactory(this)
			?? throw new ArgumentNullException(nameof(serviceProviderFactory));
	}

	public ClientMocks Clients { get; } = new();

	public ServiceMocks Services { get; } = new();

	public IServiceProvider ServiceProvider { get; }

	public FakeTimeProvider Time { get; } = new();

	/// <summary>The configured BGG username. Set it before you resolve the system under test.</summary>
	public string BggUsername { get; set; } = "owner";

	/// <summary>The wait between two BGG batch reads. Set it before you resolve the system under test.</summary>
	public double BatchDelaySeconds { get; set; }

	public sealed class ClientMocks
	{
		public Mock<IBggClient> BggClientMock { get; } = new();

		public void HasCollection(params BggCollectionItem[] items)
		{
			BggClientMock
				.Setup(c => c.GetCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(items);
		}

		public void HasExpansionCollection(params BggCollectionItem[] items)
		{
			BggClientMock
				.Setup(c => c.GetExpansionCollectionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(items);
		}

		/// <summary>
		/// Answers each batch read with details of the asked ids, without <paramref name="leftOut"/>.
		/// Returns the id lists that were asked for.
		/// </summary>
		public List<int[]> AnswersBatches(params int[] leftOut)
		{
			var batches = new List<int[]>();
			BggClientMock
				.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
				.Callback<IReadOnlyCollection<int>, CancellationToken>((ids, _) => batches.Add(ids.ToArray()))
				.ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
					ids.Except(leftOut).ToDictionary(id => id, id => BggGameDetailsFactory.Create(bggId: id)));
			return batches;
		}

		public void HasBatchDetails(params BggGameDetails[] details)
		{
			BggClientMock
				.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(details.ToDictionary(game => game.BggId));
		}

		public void HasGameDetails(params BggGameDetails[] details)
		{
			foreach (var game in details)
			{
				BggClientMock
					.Setup(c => c.GetGameDetailsAsync(game.BggId, It.IsAny<CancellationToken>()))
					.ReturnsAsync(game);
			}
		}
	}

	public sealed class ServiceMocks
	{
		public Mock<IMediator> MediatorMock { get; } = new();

		public Mock<IBggSyncQueue> SyncQueueMock { get; } = new();

		public Mock<IBggSyncJobStates> SyncJobStatesMock { get; } = new();

		public Mock<IBggSyncRunLog> SyncRunLogMock { get; } = new();

		public Mock<IBggRefreshRunLog> RefreshRunLogMock { get; } = new();

		public Mock<IBggRunErrorLog> RunErrorLogMock { get; } = new();

		public Mock<IBggJobSchedule> JobScheduleMock { get; } = new();

		public List<BggRefreshRunRecord> CaptureRefreshRuns()
		{
			var runs = new List<BggRefreshRunRecord>();
			RefreshRunLogMock
				.Setup(l => l.RecordAsync(It.IsAny<BggRefreshRunRecord>(), It.IsAny<CancellationToken>()))
				.Callback<BggRefreshRunRecord, CancellationToken>((run, _) => runs.Add(run))
				.Returns(Task.CompletedTask);
			return runs;
		}

		public void HasDueGames(params BggRefreshCandidateDto[] candidates)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetGamesDueForBggRefreshQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(candidates);
		}

		/// <summary>
		/// Applies every refresh command as a change of each of its games, except the games in
		/// <paramref name="refused"/>. Returns the commands that were sent.
		/// </summary>
		public List<RefreshGamesFromBggCommand> AppliesRefreshes(params Guid[] refused)
		{
			var commands = new List<RefreshGamesFromBggCommand>();
			MediatorMock
				.Setup(m => m.Send(It.IsAny<RefreshGamesFromBggCommand>(), It.IsAny<CancellationToken>()))
				.Callback<IRequest<RefreshGamesFromBggResult>, CancellationToken>((command, _) => commands.Add((RefreshGamesFromBggCommand)command))
				.ReturnsAsync((IRequest<RefreshGamesFromBggResult> request, CancellationToken _) =>
				{
					var games = ((RefreshGamesFromBggCommand)request).Games;
					var failed = games.Select(g => g.GameId).Intersect(refused).ToList();
					return new RefreshGamesFromBggResult(games.Count - failed.Count, games.Count - failed.Count, failed);
				});
			return commands;
		}

		public List<BggSyncRunRecord> CaptureSyncRuns()
		{
			var runs = new List<BggSyncRunRecord>();
			SyncRunLogMock
				.Setup(l => l.RecordAsync(It.IsAny<BggSyncRunRecord>(), It.IsAny<CancellationToken>()))
				.Callback<BggSyncRunRecord, CancellationToken>((run, _) => runs.Add(run))
				.Returns(Task.CompletedTask);
			return runs;
		}

		public void HasActiveSyncJob(BggSyncActiveJob job)
		{
			SyncJobStatesMock
				.Setup(s => s.GetActiveAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(job);
		}

		public void HasLatestSyncRun(BggSyncRunRecord run)
		{
			SyncRunLogMock
				.Setup(l => l.GetLatestAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(run);
		}

		public void HasLatestRefreshRun(BggRefreshRunRecord run)
		{
			RefreshRunLogMock
				.Setup(l => l.GetLatestAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(run);
		}

		public void HasRunErrors(params BggRunErrorRecord[] errors)
		{
			RunErrorLogMock
				.Setup(l => l.GetErrorsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(errors);
		}

		public void HasNextRuns(DateTimeOffset? membershipSync, DateTimeOffset? refresh)
		{
			JobScheduleMock
				.Setup(s => s.GetNextRunsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(new BggJobNextRuns(membershipSync, refresh));
		}

		public void HasNoRuns()
		{
			SyncRunLogMock
				.Setup(l => l.GetLatestAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync((BggSyncRunRecord?)null);
			RefreshRunLogMock
				.Setup(l => l.GetLatestAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync((BggRefreshRunRecord?)null);
			HasRunErrors();
		}

		public void HasLocalGames(params CollectedGameDto[] games)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(games);
		}

		public void HasPendingRemoves(params int[] bggIds)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetPendingBggRemovesQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(bggIds);
		}
	}
}