using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Commands;

public sealed class RefreshGamesFromBggCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private static readonly DateTime _refreshedAt = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	private readonly GameCollectionTestContext _context;
	private readonly RefreshGamesFromBggCommandHandler _handler;

	public RefreshGamesFromBggCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RefreshGamesFromBggCommandHandler>();
	}

	[Fact]
	[Trait("AC", "142UC1")]
	public async Task Handle_BggReportsOtherValues_SavesTheNewValuesAndCountsTheChange()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasCollection(game);
		var answer = BggGameRefreshFactory.SameAs(game) with
		{
			BggRating = 8.4m,
			BggWeight = 3.6m,
			BestPlayerCountMin = 2,
			BestPlayerCountMax = 3,
			PlayTimeMinutes = 75,
			MinPlayTimeMinutes = 45,
			MaxPlayTimeMinutes = 100,
			MinAge = 13,
			Description = "Harbour masters chart a quieter coastline.",
			Categories = ["Economic"],
			Mechanics = ["Network and Route Building"],
		};

		var result = await RefreshAsync(answer);

		result.Refreshed.ShouldBe(1);
		result.Changed.ShouldBe(1);
		result.FailedGameIds.ShouldBeEmpty();
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateRefreshedAsync(
				It.Is<CollectedGame>(g => g.Id == game.Id
					&& g.BggRating == new BggRating(8.4m)
					&& g.BggWeight == new BggWeight(3.6m)
					&& g.PlayTime == new PlayTime(75)
					&& g.MinAge == 13
					&& g.Description == answer.Description
					&& g.Categories.SequenceEqual(answer.Categories)
					&& g.Mechanics.SequenceEqual(answer.Mechanics)
					&& g.LastChangedAt == _refreshedAt),
				It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[InlineData(53100, 512)]
	[InlineData(52900, 498)]
	[Trait("AC", "143UC4")]
	public async Task Handle_BggReportsANewRatingCountOrRank_SavesItAndCountsTheChange(int ratingCount, int rank)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ratingCount: 52900, rank: 512);
		_context.Repositories.HasCollection(game);
		var answer = BggGameRefreshFactory.SameAs(game) with { BggRatingCount = ratingCount, BggRank = rank };

		var result = await RefreshAsync(answer);

		result.Changed.ShouldBe(1);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateRefreshedAsync(
				It.Is<CollectedGame>(g => g.Id == game.Id
					&& g.BggRatingCount == new BggRatingCount(ratingCount)
					&& g.BggRank == new BggRank(rank)
					&& g.LastChangedAt == _refreshedAt),
				It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "142UC2")]
	public async Task Handle_BggReportsTheStoredValues_MovesOnlyTheLastRefreshTime()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasCollection(game);

		var result = await RefreshAsync(BggGameRefreshFactory.SameAs(game));

		result.Refreshed.ShouldBe(1);
		result.Changed.ShouldBe(0);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.MarkRefreshedAsync(
				It.Is<IReadOnlyCollection<GameId>>(ids => ids.Single() == game.Id),
				_refreshedAt,
				It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateRefreshedAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "142UC9")]
	public async Task Handle_OneAnswerCannotBeApplied_ReportsThatGameAndSavesTheOther()
	{
		var refused = CollectedGameFactory.CreateStoredBgg(bggId: 13);
		var saved = CollectedGameFactory.CreateStoredBgg(name: "Azul", bggId: 230802);
		_context.Repositories.HasCollection(refused, saved);

		var result = await RefreshAsync(
			BggGameRefreshFactory.SameAs(refused) with { BggRating = 11m },
			BggGameRefreshFactory.SameAs(saved) with { BggRating = 6.2m });

		result.FailedGameIds.ShouldBe([refused.Id.Value]);
		result.Refreshed.ShouldBe(1);
		refused.LastRefreshedAt.ShouldBeNull();
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateRefreshedAsync(saved, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateRefreshedAsync(refused, It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.MarkRefreshedAsync(It.IsAny<IReadOnlyCollection<GameId>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	public async Task Handle_GameDeletedSinceItWasSelected_IsNeitherCountedNorFailed()
	{
		var deleted = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasCollection();

		var result = await RefreshAsync(BggGameRefreshFactory.SameAs(deleted));

		result.Refreshed.ShouldBe(0);
		result.FailedGameIds.ShouldBeEmpty();
	}

	private Task<RefreshGamesFromBggResult> RefreshAsync(params BggGameRefresh[] answers) =>
		_handler.Handle(new RefreshGamesFromBggCommand(answers, _refreshedAt), TestContext.Current.CancellationToken);
}