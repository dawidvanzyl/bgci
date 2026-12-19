using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameOwnerWeightVoteTests
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "194UC3")]
	public void SetOwnerWeightVote_NothingUnsent_KeepsTheVoteBggHoldsAndStartsPending()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));

		game.SetOwnerWeightVote(new OwnerWeightVote(4), requestId);

		game.OwnerValues.WeightVote.ShouldBe(4);
		game.WeightKnownOnBgg.ShouldBe(2);
		game.PendingWeightRequestId.ShouldBe(requestId);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void SetOwnerWeightVote_AnotherSaveWhileUnsent_KeepsTheFirstKnownVote()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));
		game.SetOwnerWeightVote(new OwnerWeightVote(4), Guid.NewGuid());

		game.SetOwnerWeightVote(new OwnerWeightVote(5), Guid.NewGuid());

		game.WeightKnownOnBgg.ShouldBe(2);
		game.OwnerValues.WeightVote.ShouldBe(5);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public void ClearOwnerWeightVote_NothingUnsent_KeepsTheVoteBggHoldsAndStartsPending()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));

		game.ClearOwnerWeightVote(Guid.NewGuid());

		game.OwnerValues.WeightVote.ShouldBeNull();
		game.WeightKnownOnBgg.ShouldBe(2);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void SetOwnerWeightVote_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => game.SetOwnerWeightVote(new OwnerWeightVote(3), Guid.NewGuid()));
		Should.Throw<InvalidOperationException>(() => game.ClearOwnerWeightVote(Guid.NewGuid()));
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void SetOwnerWeightVote_WhileARatingIsUnsent_LeavesTheRatingSendAlone()
	{
		var ratingRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(8m), ratingRequest);

		game.SetOwnerWeightVote(new OwnerWeightVote(3), Guid.NewGuid());

		game.PendingRatingRequestId.ShouldBe(ratingRequest);
		game.RatingKnownOnBgg.ShouldBe(7m);
		game.OwnerValues.Rating.ShouldBe(8m);
		game.OwnerValues.WeightVote.ShouldBe(3);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void MarkOwnerValueSent_Weight_ClearsOnlyTheWeightSend()
	{
		var weightRequest = Guid.NewGuid();
		var ratingRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), ratingRequest);
		game.SetOwnerWeightVote(new OwnerWeightVote(3), weightRequest);

		var marked = game.MarkOwnerValueSent(OwnerValueKind.Weight, weightRequest);

		marked.ShouldBeTrue();
		game.PendingWeightRequestId.ShouldBeNull();
		game.WeightSendState.ShouldBeNull();
		game.WeightKnownOnBgg.ShouldBeNull();
		game.OwnerValues.WeightVote.ShouldBe(3);
		game.PendingRatingRequestId.ShouldBe(ratingRequest);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void MarkOwnerValueSent_WeightWithTheRatingRequestId_ChangesNothing()
	{
		var ratingRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), ratingRequest);
		game.SetOwnerWeightVote(new OwnerWeightVote(3), Guid.NewGuid());

		game.MarkOwnerValueSent(OwnerValueKind.Weight, ratingRequest).ShouldBeFalse();

		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public void MarkOwnerValueFailed_Weight_SetsFailedAndKeepsTheVote()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerWeightVote(new OwnerWeightVote(3), requestId);

		game.MarkOwnerValueFailed(OwnerValueKind.Weight, requestId).ShouldBeTrue();

		game.WeightSendState.ShouldBe(OwnerValueSendState.Failed);
		game.OwnerValues.WeightVote.ShouldBe(3);
		game.RatingSendState.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void MarkOwnerValueRetriedAndUndo_Weight_MoveTheWeightStateOnly()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerWeightVote(new OwnerWeightVote(3), requestId);
		game.MarkOwnerValueFailed(OwnerValueKind.Weight, requestId);

		var earlier = game.MarkOwnerValueRetried(OwnerValueKind.Weight, requestId);

		earlier.ShouldBe(OwnerValueSendState.Failed);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
		game.UndoOwnerValueRetry(OwnerValueKind.Weight, requestId, OwnerValueSendState.Failed).ShouldBeTrue();
		game.WeightSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void CancelOwnerValueSend_Weight_PutsBackTheVoteBggHoldsAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, 2, [], null));
		game.SetOwnerWeightVote(new OwnerWeightVote(5), requestId);
		game.SetOwnerRating(new OwnerRating(9m), Guid.NewGuid());

		var cancelled = game.CancelOwnerValueSend(OwnerValueKind.Weight, requestId);

		cancelled.ShouldBeTrue();
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingWeightRequestId.ShouldBeNull();
		game.WeightKnownOnBgg.ShouldBeNull();
		game.PendingRatingRequestId.ShouldNotBeNull();
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void RestoreSend_WeightSnapshot_PutsBackTheWholeNumbersAndLeavesTheRating()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(7.25m, 2, [], null),
			pendingWeightRequestId: older,
			weightSendState: OwnerValueSendState.Failed,
			weightKnownOnBgg: 1);
		var snapshot = game.TakeSendSnapshot(OwnerValueKind.Weight);
		game.SetOwnerWeightVote(new OwnerWeightVote(5), Guid.NewGuid());

		game.RestoreSend(snapshot);

		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingWeightRequestId.ShouldBe(older);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Failed);
		game.WeightKnownOnBgg.ShouldBe(1);
		game.OwnerValues.Rating.ShouldBe(7.25m);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void TakeSendSnapshot_Kinds_KeepEachValueInItsOwnType()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7.25m, 3, [], null));

		var rating = game.TakeSendSnapshot(OwnerValueKind.Rating).ShouldBeOfType<RatingSendSnapshot>();
		var weight = game.TakeSendSnapshot(OwnerValueKind.Weight).ShouldBeOfType<WeightSendSnapshot>();

		rating.Rating.ShouldBe(7.25m);
		weight.WeightVote.ShouldBe(3);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public void UndoOwnerValueCancelAndKeepSent_Weight_FollowTheSameGuardsAsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));
		game.SetOwnerWeightVote(new OwnerWeightVote(5), requestId);
		var snapshot = game.TakeSendSnapshot(OwnerValueKind.Weight);
		game.CancelOwnerValueSend(OwnerValueKind.Weight, requestId);

		game.UndoOwnerValueCancel(requestId, snapshot).ShouldBeTrue();

		game.OwnerValues.WeightVote.ShouldBe(5);
		game.PendingWeightRequestId.ShouldBe(requestId);
		game.KeepSentOwnerValue(snapshot).ShouldBeFalse();
		game.CancelOwnerValueSend(OwnerValueKind.Weight, requestId);
		game.KeepSentOwnerValue(snapshot).ShouldBeTrue();
		game.OwnerValues.WeightVote.ShouldBe(5);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void ImportOwnerValues_WeightUnsent_KeepsTheVoteAndRecordsTheImportedOneAsKnown()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerWeightVote(new OwnerWeightVote(5), Guid.NewGuid());

		game.ImportOwnerValues(new OwnerValues(6m, 2, [], null), _importedAt);

		game.OwnerValues.WeightVote.ShouldBe(5);
		game.WeightKnownOnBgg.ShouldBe(2);
		game.OwnerValues.Rating.ShouldBe(6m);
		game.ImportedOwnerValues.WeightVote.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public void ImportOwnerValues_NothingUnsent_TakesTheImportedVote()
	{
		var game = CollectedGameFactory.CreateStoredBgg();

		game.ImportOwnerValues(new OwnerValues(null, 4, [], null), _importedAt);

		game.OwnerValues.WeightVote.ShouldBe(4);
	}
}
