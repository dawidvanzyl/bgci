using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameRatingSendStateTests
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "193UC6")]
	public void SetOwnerRating_NothingUnsent_KeepsTheRatingBggHoldsAndStartsPending()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));

		game.SetOwnerRating(new OwnerRating(8m), Guid.NewGuid());

		game.RatingKnownOnBgg.ShouldBe(7m);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void SetOwnerRating_AnotherSaveWhileUnsent_KeepsTheFirstKnownRating()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(8m), Guid.NewGuid());

		game.SetOwnerRating(new OwnerRating(9m), Guid.NewGuid());

		game.RatingKnownOnBgg.ShouldBe(7m);
		game.OwnerValues.Rating.ShouldBe(9m);
	}

	[Fact]
	[Trait("AC", "193UC7")]
	public void ClearOwnerRating_NothingUnsent_KeepsTheRatingBggHoldsAndStartsPending()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));

		game.ClearOwnerRating(Guid.NewGuid());

		game.RatingKnownOnBgg.ShouldBe(7m);
		game.OwnerValues.Rating.ShouldBeNull();
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public void MarkOwnerRatingFailed_SameRequest_SetsFailedAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(8m), requestId);

		var marked = game.MarkOwnerValueFailed(OwnerValueKind.Rating, requestId);

		marked.ShouldBeTrue();
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.OwnerValues.Rating.ShouldBe(8m);
	}

	[Fact]
	[Trait("AC", "193UC9")]
	public void MarkOwnerRatingFailed_OlderRequestOrAlreadyFailed_ChangesNothing()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), requestId);

		game.MarkOwnerValueFailed(OwnerValueKind.Rating, Guid.NewGuid()).ShouldBeFalse();
		game.MarkOwnerValueFailed(OwnerValueKind.Rating, requestId).ShouldBeTrue();
		game.MarkOwnerValueFailed(OwnerValueKind.Rating, requestId).ShouldBeFalse();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.OwnerValues.Rating.ShouldBe(8m);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void MarkOwnerRatingWaiting_PendingRequest_SetsWaitingAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerRating(new OwnerRating(8m), requestId);

		var marked = game.MarkOwnerValueWaiting(OwnerValueKind.Rating, requestId);

		marked.ShouldBeTrue();
		game.RatingSendState.ShouldBe(OwnerValueSendState.WaitingForBgg);
		game.OwnerValues.Rating.ShouldBe(8m);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void MarkOwnerRatingWaiting_FailedRequest_StaysFailed()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);

		game.MarkOwnerValueWaiting(OwnerValueKind.Rating, requestId).ShouldBeFalse();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void MarkOwnerRatingPending_WaitingRequest_MovesBackToPending()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.WaitingForBgg);

		game.MarkOwnerValuePending(OwnerValueKind.Rating, requestId).ShouldBeTrue();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void MarkOwnerRatingRetried_FailedRequest_BecomesPendingAndReturnsTheEarlierState()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);

		var earlier = game.MarkOwnerValueRetried(OwnerValueKind.Rating, requestId);

		earlier.ShouldBe(OwnerValueSendState.Failed);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void MarkOwnerRatingRetried_PendingOrOlderRequest_ReturnsNull()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId);

		game.MarkOwnerValueRetried(OwnerValueKind.Rating, requestId).ShouldBeNull();
		game.MarkOwnerValueRetried(OwnerValueKind.Rating, Guid.NewGuid()).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void UndoOwnerRatingRetry_StillPendingForTheSameRequest_PutsTheEarlierStateBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);
		var earlier = game.MarkOwnerValueRetried(OwnerValueKind.Rating, requestId)!.Value;

		game.UndoOwnerValueRetry(OwnerValueKind.Rating, requestId, earlier).ShouldBeTrue();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void UndoOwnerRatingRetry_RatingWasSentOrReplaced_ChangesNothing()
	{
		var requestId = Guid.NewGuid();
		var sent = CollectedGameFactory.CreateStoredBgg();
		var replaced = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: Guid.NewGuid());

		sent.UndoOwnerValueRetry(OwnerValueKind.Rating, requestId, OwnerValueSendState.Failed).ShouldBeFalse();
		replaced.UndoOwnerValueRetry(OwnerValueKind.Rating, requestId, OwnerValueSendState.Failed).ShouldBeFalse();

		sent.RatingSendState.ShouldBeNull();
		replaced.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void CancelOwnerRatingSend_SameRequest_ShowsTheRatingKnownFromBggAndClearsTheSend()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, 2, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);

		var cancelled = game.CancelOwnerValueSend(OwnerValueKind.Rating, requestId);

		cancelled.ShouldBeTrue();
		game.OwnerValues.Rating.ShouldBe(7m);
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingRatingRequestId.ShouldBeNull();
		game.RatingSendState.ShouldBeNull();
		game.RatingKnownOnBgg.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void CancelOwnerRatingSend_ChainOfUnsentSaves_ShowsTheFirstKnownRating()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(8m), Guid.NewGuid());
		var last = Guid.NewGuid();
		game.SetOwnerRating(new OwnerRating(9m), last);

		game.CancelOwnerValueSend(OwnerValueKind.Rating, last).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC7")]
	public void CancelOwnerRatingSend_UnsentClear_PutsTheOldRatingBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.ClearOwnerRating(requestId);

		game.CancelOwnerValueSend(OwnerValueKind.Rating, requestId).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public void CancelOwnerRatingSend_OtherRequest_ChangesNothing()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);

		game.CancelOwnerValueSend(OwnerValueKind.Rating, Guid.NewGuid()).ShouldBeFalse();

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void UndoOwnerValueCancel_NothingNewerWasSaved_PutsTheSendBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);
		game.CancelOwnerValueSend(OwnerValueKind.Rating, requestId);

		game.UndoOwnerValueCancel(requestId, new RatingSendSnapshot(9m, 7m, null, OwnerValueSendState.Failed)).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBe(requestId);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.RatingKnownOnBgg.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void UndoOwnerValueCancel_ANewerSendHoldsTheGame_ChangesNothing()
	{
		var newer = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(5m, null, [], null), pendingRatingRequestId: newer);

		game.UndoOwnerValueCancel(Guid.NewGuid(), new RatingSendSnapshot(9m, 7m, null, OwnerValueSendState.Pending)).ShouldBeFalse();
		game.KeepSentOwnerValue(new RatingSendSnapshot(9m, null, null, null)).ShouldBeFalse();

		game.OwnerValues.Rating.ShouldBe(5m);
		game.PendingRatingRequestId.ShouldBe(newer);
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public void KeepSentOwnerValue_NoSendHoldsTheGame_ShowsTheSentRating()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));

		game.KeepSentOwnerValue(new RatingSendSnapshot(9m, null, null, null)).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void MarkOwnerRatingSent_SameRequest_ClearsTheStateAndTheKnownRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);

		game.MarkOwnerValueSent(OwnerValueKind.Rating, requestId).ShouldBeTrue();

		game.RatingSendState.ShouldBeNull();
		game.RatingKnownOnBgg.ShouldBeNull();
		game.OwnerValues.Rating.ShouldBe(9m);
	}

	[Fact]
	[Trait("AC", "193UC9")]
	public void ImportOwnerValues_RatingUnsent_KeepsMyRatingAndTakesTheImportAsTheRatingKnownFromBgg()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), Guid.NewGuid());

		game.ImportOwnerValues(new OwnerValues(6m, null, [], null), _importedAt);

		game.OwnerValues.Rating.ShouldBe(9m);
		game.RatingKnownOnBgg.ShouldBe(6m);
	}

	[Theory]
	[InlineData(OwnerValueSendState.Failed)]
	[InlineData(OwnerValueSendState.WaitingForBgg)]
	[Trait("AC", "193UC9")]
	public void SendStateChange_AnyState_NeverChangesTheStoredRating(OwnerValueSendState state)
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8m, 3, ["4"], 10), pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Pending);

		if (state == OwnerValueSendState.Failed)
			game.MarkOwnerValueFailed(OwnerValueKind.Rating, requestId);
		else
			game.MarkOwnerValueWaiting(OwnerValueKind.Rating, requestId);

		game.OwnerValues.Rating.ShouldBe(8m);
		game.OwnerValues.WeightVote.ShouldBe(3);
		game.OwnerValues.BestPlayerCounts.ShouldBe(["4"]);
		game.OwnerValues.AgeVote.ShouldBe(10);
	}
}