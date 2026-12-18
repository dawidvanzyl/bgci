using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Commands;

public sealed class ImportOwnerValuesCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	private readonly GameCollectionTestContext _context;
	private readonly ImportOwnerValuesCommandHandler _handler;

	public ImportOwnerValuesCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<ImportOwnerValuesCommandHandler>();
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task Handle_KnownGame_StoresTheValuesTheImportedCopyAndTheTime()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await _handler.Handle(
			new ImportOwnerValuesCommand(game.Id.Value, new OwnerValuesDto(8.5m, 2, ["4"], 10), _importedAt),
			CancellationToken.None);

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(
				It.Is<CollectedGame>(g => g.OwnerValues.Rating == 8.5m
					&& g.OwnerValues.WeightVote == 2
					&& g.OwnerValues.BestPlayerCounts.SequenceEqual(new[] { "4" })
					&& g.OwnerValues.AgeVote == 10
					&& g.ImportedOwnerValues.Rating == 8.5m
					&& g.OwnerValuesImportedAt == _importedAt),
				It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task Handle_GameRemovedMeanwhile_StoresNothing()
	{
		await _handler.Handle(
			new ImportOwnerValuesCommand(Guid.NewGuid(), new OwnerValuesDto(8.5m, null, [], null), _importedAt),
			CancellationToken.None);

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}
}
