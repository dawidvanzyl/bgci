using GameCollection.Application.Abstractions;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using Moq;

namespace GameCollection.Testing;

/// <summary>
/// One isolated set of fakes and one service provider per test. Tests configure the mocks,
/// then resolve the system under test from <see cref="ServiceProvider"/>.
/// </summary>
public sealed class GameCollectionTestContext
{
	public GameCollectionTestContext(Func<GameCollectionTestContext, IServiceProvider> serviceProviderFactory)
	{
		ServiceProvider = serviceProviderFactory(this)
			?? throw new ArgumentNullException(nameof(serviceProviderFactory));
	}

	public RepositoryMocks Repositories { get; } = new();

	public ServiceMocks Services { get; } = new();

	public IServiceProvider ServiceProvider { get; }

	public sealed class RepositoryMocks
	{
		public Mock<ICollectedGameRepository> CollectedGameRepositoryMock { get; } = new();

		/// <summary>Makes the repository hold exactly <paramref name="games"/> for the reads of many games.</summary>
		public void HasCollection(params CollectedGame[] games)
		{
			CollectedGameRepositoryMock
				.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(games);
			CollectedGameRepositoryMock
				.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<GameId>>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((IReadOnlyCollection<GameId> ids, CancellationToken _) => games.Where(g => ids.Contains(g.Id)).ToList());
		}

		/// <summary>Makes the repository return <paramref name="game"/> when asked for its id.</summary>
		public void HasStored(CollectedGame game)
		{
			CollectedGameRepositoryMock
				.Setup(r => r.GetByIdAsync(game.Id, It.IsAny<CancellationToken>()))
				.ReturnsAsync(game);
		}
	}

	public sealed class ServiceMocks
	{
		public Mock<IBggWriteQueue> BggWriteQueueMock { get; } = new();

		public void QueueAddThrows(Exception exception)
		{
			BggWriteQueueMock
				.Setup(q => q.QueueAddAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}

		public void QueueRemoveThrows(Exception exception)
		{
			BggWriteQueueMock
				.Setup(q => q.QueueRemoveAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(exception);
		}
	}
}