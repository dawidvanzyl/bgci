using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameOwnerRatingTests
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "192UC4")]
	public void SetOwnerRating_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => game.SetOwnerRating(new OwnerRating(8m), Guid.NewGuid()));
	}

	[Fact]
	[Trait("AC", "192UC4")]
	public void ClearOwnerRating_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => game.ClearOwnerRating(Guid.NewGuid()));
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public void SetOwnerRating_BggGame_HoldsTheRatingAndTheRequestAndKeepsTheOtherValues()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, 2, ["4"], 10));
		var requestId = Guid.NewGuid();

		game.SetOwnerRating(new OwnerRating(8.5m), requestId);

		game.OwnerValues.Rating.ShouldBe(8.5m);
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.OwnerValues.BestPlayerCounts.ShouldBe(["4"]);
		game.OwnerValues.AgeVote.ShouldBe(10);
		game.PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public void ClearOwnerRating_BggGame_HoldsNoRatingAndTheRequest()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, 2, [], null));
		var requestId = Guid.NewGuid();

		game.ClearOwnerRating(requestId);

		game.OwnerValues.Rating.ShouldBeNull();
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public void RestoreSend_AfterASave_PutsBackTheRatingTheMarkAndTheSendState()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, null, [], null), pendingRatingRequestId: older, ratingSendState: OwnerValueSendState.Failed, ratingKnownOnBgg: 5m);
		game.SetOwnerRating(new OwnerRating(9m), Guid.NewGuid());

		game.RestoreSend(new RatingSendSnapshot(6m, 5m, older, OwnerValueSendState.Failed));

		game.OwnerValues.Rating.ShouldBe(6m);
		game.PendingRatingRequestId.ShouldBe(older);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.RatingKnownOnBgg.ShouldBe(5m);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public void MarkOwnerRatingSent_SameRequest_DropsTheMarkAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), requestId);

		var marked = game.MarkOwnerValueSent(OwnerValueKind.Rating, requestId);

		marked.ShouldBeTrue();
		game.PendingRatingRequestId.ShouldBeNull();
		game.OwnerValues.Rating.ShouldBe(8m);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public void MarkOwnerRatingSent_OlderRequest_ReturnsFalseAndKeepsTheMark()
	{
		var newer = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), newer);

		var marked = game.MarkOwnerValueSent(OwnerValueKind.Rating, Guid.NewGuid());

		marked.ShouldBeFalse();
		game.PendingRatingRequestId.ShouldBe(newer);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public void ImportOwnerValues_RatingPending_KeepsMyRatingAndTakesTheOtherValuesAndTheImportedCopy()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, null, [], null));
		var requestId = Guid.NewGuid();
		game.SetOwnerRating(new OwnerRating(9m), requestId);
		var fromBgg = new OwnerValues(6m, 3, ["3"], 12);

		game.ImportOwnerValues(fromBgg, _importedAt);

		game.OwnerValues.Rating.ShouldBe(9m);
		game.OwnerValues.WeightVote.ShouldBe(3);
		game.OwnerValues.BestPlayerCounts.ShouldBe(["3"]);
		game.OwnerValues.AgeVote.ShouldBe(12);
		game.ImportedOwnerValues.ShouldBeSameAs(fromBgg);
		game.PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public void ImportOwnerValues_NoRatingPending_TakesTheRatingFromBgg()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, null, [], null));

		game.ImportOwnerValues(new OwnerValues(7m, null, [], null), _importedAt);

		game.OwnerValues.Rating.ShouldBe(7m);
	}
}