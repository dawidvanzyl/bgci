using GameCollection.Application.Queries;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Queries;

public sealed class GetGameByIdQueryHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly GetGameByIdQueryHandler _handler;

	public GetGameByIdQueryHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<GetGameByIdQueryHandler>();
	}

	[Theory]
	[Trait("AC", "192UC15")]
	[InlineData(true, "pending")]
	[InlineData(false, null)]
	public async Task Handle_GameWithAPendingRating_ReturnsThePendingStatusOnlyWhileItWaits(bool pending, string? expected)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8.5m, null, [], null), pendingRatingRequestId: pending ? Guid.NewGuid() : null);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerRatingStatus.ShouldBe(expected);
	}

	[Theory]
	[Trait("AC", "193UC13")]
	[InlineData(OwnerValueSendState.Pending, "pending", false)]
	[InlineData(OwnerValueSendState.WaitingForBgg, "pending", true)]
	[InlineData(OwnerValueSendState.Failed, "failed", false)]
	public async Task Handle_GameWithAnUnsentRating_ReturnsTheStatusAndWhetherItWaitsForBgg(OwnerValueSendState state, string status, bool waits)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8.5m, null, [], null), pendingRatingRequestId: Guid.NewGuid(), ratingSendState: state);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerRatingStatus.ShouldBe(status);
		result.OwnerRatingWaitsForBgg.ShouldBe(waits);
		result.OwnerRating.ShouldBe(8.5m);
	}

	[Theory]
	[Trait("AC", "195UC11")]
	[InlineData(OwnerValueSendState.Pending, "pending", false)]
	[InlineData(OwnerValueSendState.WaitingForBgg, "pending", true)]
	[InlineData(OwnerValueSendState.Failed, "failed", false)]
	public async Task Handle_GameWithAnUnsentAgeVote_ReturnsTheAgeStatusAndWhetherItWaitsForBggAndLeavesTheOtherStatuses(OwnerValueSendState state, string status, bool waits)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 10), pendingAgeRequestId: Guid.NewGuid(), ageSendState: state);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerAgeStatus.ShouldBe(status);
		result.OwnerAgeWaitsForBgg.ShouldBe(waits);
		result.OwnerAgeVote.ShouldBe(10);
		result.OwnerRatingStatus.ShouldBeNull();
		result.OwnerWeightStatus.ShouldBeNull();
	}

	[Theory]
	[Trait("AC", "194UC11")]
	[InlineData(OwnerValueSendState.Pending, "pending", false)]
	[InlineData(OwnerValueSendState.WaitingForBgg, "pending", true)]
	[InlineData(OwnerValueSendState.Failed, "failed", false)]
	public async Task Handle_GameWithAnUnsentWeightVote_ReturnsTheWeightStatusAndWhetherItWaitsForBggAndLeavesTheRatingStatus(OwnerValueSendState state, string status, bool waits)
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 3, [], null), pendingWeightRequestId: Guid.NewGuid(), weightSendState: state);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerWeightStatus.ShouldBe(status);
		result.OwnerWeightWaitsForBgg.ShouldBe(waits);
		result.OwnerWeightVote.ShouldBe(3);
		result.OwnerRatingStatus.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "191UC12")]
	public async Task Handle_GameWithOwnerValues_ReturnsTheFourValues()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7.3m, 3, ["2", "3"], 12));
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerRating.ShouldBe(7.3m);
		result.OwnerWeightVote.ShouldBe(3);
		result.OwnerBestPlayerCounts.ShouldBe(["2", "3"]);
		result.OwnerAgeVote.ShouldBe(12);
	}

	[Fact]
	[Trait("AC", "191UC12")]
	public async Task Handle_GameWithNoOwnerValues_ReturnsEmptyValues()
	{
		var game = CollectedGameFactory.CreateFromBgg();
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetGameByIdQuery(game.Id.Value), CancellationToken.None);

		result.ShouldNotBeNull();
		result.OwnerRating.ShouldBeNull();
		result.OwnerBestPlayerCounts.ShouldBeEmpty();
	}
}