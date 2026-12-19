using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using Jobs.Application.Abstractions;
using Jobs.Application.LiveTest;
using Jobs.Application.Models;
using MediatR;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Jobs.Testing;

/// <summary>
/// One isolated set of fakes and one service provider per test. Tests configure the mocks,
/// then resolve the system under test from <see cref="ServiceProvider"/>.
/// </summary>
public sealed class JobsTestContext
{
	public JobsTestContext(Func<JobsTestContext, IServiceProvider> serviceProviderFactory)
	{
		ServiceProvider = serviceProviderFactory(this)
			?? throw new ArgumentNullException(nameof(serviceProviderFactory));
	}

	public RepositoryMocks Repositories { get; } = new();

	public ServiceMocks Services { get; } = new();

	public SecretValues Secrets { get; } = new();

	public FakeTimeProvider Time { get; } = new();

	public IServiceProvider ServiceProvider { get; }

	/// <summary>The configured account values that the redactor of this context masks.</summary>
	public sealed class SecretValues
	{
		public string OwnerUsername { get; } = "CardboardOwner";

		public string OwnerPassword { get; } = "owner-pass-4711";

		public string OwnerBearerToken { get; } = "owner-token-4712";

		public string TestUsername { get; } = "MeepleTester";

		public string TestPassword { get; } = "tester-pass-4713";

		public string TestBearerToken { get; } = "tester-token-4714";

		public IReadOnlyList<string> All() =>
			[OwnerUsername, OwnerPassword, OwnerBearerToken, TestUsername, TestPassword, TestBearerToken];

		/// <summary>A text that repeats every value, with the usernames in another case.</summary>
		public string Echoed() =>
			string.Join(' ', OwnerUsername.ToUpperInvariant(), OwnerPassword, OwnerBearerToken, TestUsername.ToLowerInvariant(), TestPassword, TestBearerToken);
	}

	public sealed class RepositoryMocks
	{
		public Mock<IBggWriteRequestRepository> BggWriteRequestRepositoryMock { get; } = new();

		/// <summary>Makes the repository return <paramref name="request"/> when asked for its id, and count one more attempt than it holds.</summary>
		public void HasStored(BggWriteRequest request)
		{
			BggWriteRequestRepositoryMock
				.Setup(r => r.GetAsync(request.Id, It.IsAny<CancellationToken>()))
				.ReturnsAsync(request);
			BggWriteRequestRepositoryMock
				.Setup(r => r.StartAttemptAsync(request.Id, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(request.Attempts + 1);
		}

		public void IsNoLongerPending(Guid requestId)
		{
			BggWriteRequestRepositoryMock
				.Setup(r => r.StartAttemptAsync(requestId, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((int?)null);
		}

		/// <summary>Makes the repository return <paramref name="request"/> when asked for its id, without any attempt to start.</summary>
		public void Finds(BggWriteRequest request)
		{
			BggWriteRequestRepositoryMock
				.Setup(r => r.GetAsync(request.Id, It.IsAny<CancellationToken>()))
				.ReturnsAsync(request);
		}

		public void ErrorIs(Guid requestId, string error)
		{
			BggWriteRequestRepositoryMock
				.Setup(r => r.GetErrorAsync(requestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(error);
		}

		public void HasUnfinishedEarlierRequest(Guid requestId, bool value)
		{
			BggWriteRequestRepositoryMock
				.Setup(r => r.HasUnfinishedEarlierRequestAsync(requestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(value);
		}

		public IReadOnlyList<BggWriteCompletion> LoggedAttempts() =>
			BggWriteRequestRepositoryMock.Invocations
				.Where(i => i.Method.Name == nameof(IBggWriteRequestRepository.LogAttemptAsync))
				.Select(i => (BggWriteCompletion)i.Arguments[0])
				.ToList();

		public IReadOnlyList<BggWriteCompletion> Completions() =>
			BggWriteRequestRepositoryMock.Invocations
				.Where(i => i.Method.Name == nameof(IBggWriteRequestRepository.CompleteAsync))
				.Select(i => (BggWriteCompletion)i.Arguments[0])
				.ToList();
	}

	public sealed class ServiceMocks
	{
		public Mock<IBggCollectionWriter> BggCollectionWriterMock { get; } = new();

		public Mock<IBggTestWriteQueue> BggTestWriteQueueMock { get; } = new();

		public Mock<IBggOwnerValuesReader> BggOwnerValuesReaderMock { get; } = new();

		public Mock<IBggOwnerImportQueue> BggOwnerImportQueueMock { get; } = new();

		public Mock<IBggTestCollectionReader> BggTestCollectionReaderMock { get; } = new();

		public Mock<IBggTestAccount> BggTestAccountMock { get; } = new();

		public Mock<ILiveWritableGames> LiveWritableGamesMock { get; } = new();

		public Mock<IBggLiveTestLog> BggLiveTestLogMock { get; } = new();

		public Mock<IMediator> MediatorMock { get; } = new();

		public void GameIs(CollectedGameDto? game)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetGameByIdQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(game);
		}

		public void GameQueryThrows(Exception exception)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetGameByIdQuery>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void ImportCandidatesAre(params OwnerImportCandidateDto[] candidates)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<GetOwnerImportCandidatesQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(candidates);
		}

		public void MarkSentReturns(bool found)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<MarkGameBggSentCommand>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(found);
		}

		public void MarkFailedReturns(bool found)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(found);
		}

		public void BggAddReturns(long collectionItemId)
		{
			BggCollectionWriterMock
				.Setup(w => w.AddAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(collectionItemId);
		}

		public void BggAddThrows(Exception exception)
		{
			BggCollectionWriterMock
				.Setup(w => w.AddAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void BggFindReturns(long? collectionItemId)
		{
			BggCollectionWriterMock
				.Setup(w => w.FindCollectionItemIdAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(collectionItemId);
		}

		public void LiveWritableGameIs(LiveTestGame game)
		{
			LiveWritableGamesMock
				.Setup(g => g.Find(game.Id))
				.Returns(game);
		}

		public void TestAccountRefuses(string reason)
		{
			BggTestAccountMock
				.Setup(a => a.RefusalReason())
				.Returns(reason);
		}

		public void TestQueueReturns(Guid addRequestId, IReadOnlyDictionary<long, Guid> removeRequestIds)
		{
			BggTestWriteQueueMock
				.Setup(q => q.QueueAddAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(addRequestId);
			BggTestWriteQueueMock
				.Setup(q => q.QueueRemoveAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((int _, long collectionItemId, CancellationToken _) => removeRequestIds[collectionItemId]);
		}

		public void TestRatingQueueReturns(Guid setRequestId, Guid clearRequestId)
		{
			BggTestWriteQueueMock
				.Setup(q => q.QueueRatingAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((int _, long _, decimal? rating, CancellationToken _) => rating is null ? clearRequestId : setRequestId);
		}

		public void TestWeightVoteQueueReturns(Guid setRequestId, Guid clearRequestId)
		{
			BggTestWriteQueueMock
				.Setup(q => q.QueueWeightVoteAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((int _, int? weightVote, CancellationToken _) => weightVote is null ? clearRequestId : setRequestId);
		}

		public void TestAgeVoteQueueReturns(Guid setRequestId, Guid clearRequestId)
		{
			BggTestWriteQueueMock
				.Setup(q => q.QueueAgeVoteAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((int _, int? ageVote, CancellationToken _) => ageVote is null ? clearRequestId : setRequestId);
		}

		/// <summary>Answers one pair of age votes (minimum, maximum) per entry, in the order the live test reads them.</summary>
		public void TestAgeVoteReads(params (int? Minimum, int? Maximum)[] ageVotes)
		{
			var remaining = new Queue<(int? Minimum, int? Maximum)>(ageVotes);
			BggTestCollectionReaderMock
				.Setup(r => r.ReadAgeVotesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(() => remaining.Dequeue());
		}

		/// <summary>Answers one weight vote read per entry, in the order the live test reads them.</summary>
		public void TestWeightVoteReads(params int?[] weightVotes)
		{
			var remaining = new Queue<int?>(weightVotes);
			BggTestCollectionReaderMock
				.Setup(r => r.ReadWeightVoteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(() => remaining.Dequeue());
		}

		/// <summary>Answers one rating read per entry, in the order the live test reads them.</summary>
		public void TestRatingReads(params decimal?[] ratings)
		{
			var remaining = new Queue<decimal?>(ratings);
			BggTestCollectionReaderMock
				.Setup(r => r.ReadRatingAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(() => remaining.Dequeue());
		}

		/// <summary>Answers one test collection listing per entry, and an empty listing after the last one.</summary>
		public void TestCollectionLists(params long[][] listings)
		{
			var remaining = new Queue<long[]>(listings);
			BggTestCollectionReaderMock
				.Setup(r => r.ListCollectionItemIdsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(() => remaining.TryDequeue(out var listed) ? listed : []);
		}

		public IReadOnlyList<BggLiveTestRecord> LiveTestRecords() =>
			BggLiveTestLogMock.Invocations
				.Select(i => (BggLiveTestRecord)i.Arguments[0])
				.ToList();

		public void BggRatingThrows(Exception exception)
		{
			BggCollectionWriterMock
				.Setup(w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void BggWeightVoteThrows(Exception exception)
		{
			BggCollectionWriterMock
				.Setup(w => w.SetWeightVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void BggAgeVoteThrows(Exception exception)
		{
			BggCollectionWriterMock
				.Setup(w => w.SetAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
			BggCollectionWriterMock
				.Setup(w => w.ClearAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void MarkOwnerValueSentReturns(bool marked)
		{
			MediatorMock
				.Setup(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(marked);
		}

		public void BggRemoveThrows(Exception exception)
		{
			BggCollectionWriterMock
				.Setup(w => w.RemoveAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}
	}
}