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

		var marked = game.MarkOwnerRatingFailed(requestId);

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

		game.MarkOwnerRatingFailed(Guid.NewGuid()).ShouldBeFalse();
		game.MarkOwnerRatingFailed(requestId).ShouldBeTrue();
		game.MarkOwnerRatingFailed(requestId).ShouldBeFalse();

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

		var marked = game.MarkOwnerRatingWaiting(requestId);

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

		game.MarkOwnerRatingWaiting(requestId).ShouldBeFalse();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public void MarkOwnerRatingPending_WaitingRequest_MovesBackToPending()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.WaitingForBgg);

		game.MarkOwnerRatingPending(requestId).ShouldBeTrue();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void MarkOwnerRatingRetried_FailedRequest_BecomesPendingAndReturnsTheEarlierState()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);

		var earlier = game.MarkOwnerRatingRetried(requestId);

		earlier.ShouldBe(OwnerValueSendState.Failed);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void MarkOwnerRatingRetried_PendingOrOlderRequest_ReturnsNull()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId);

		game.MarkOwnerRatingRetried(requestId).ShouldBeNull();
		game.MarkOwnerRatingRetried(Guid.NewGuid()).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void UndoOwnerRatingRetry_StillPendingForTheSameRequest_PutsTheEarlierStateBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);
		var earlier = game.MarkOwnerRatingRetried(requestId)!.Value;

		game.UndoOwnerRatingRetry(requestId, earlier).ShouldBeTrue();

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public void UndoOwnerRatingRetry_RatingWasSentOrReplaced_ChangesNothing()
	{
		var requestId = Guid.NewGuid();
		var sent = CollectedGameFactory.CreateStoredBgg();
		var replaced = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: Guid.NewGuid());

		sent.UndoOwnerRatingRetry(requestId, OwnerValueSendState.Failed).ShouldBeFalse();
		replaced.UndoOwnerRatingRetry(requestId, OwnerValueSendState.Failed).ShouldBeFalse();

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

		var cancelled = game.CancelOwnerRatingSend(requestId);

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

		game.CancelOwnerRatingSend(last).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC7")]
	public void CancelOwnerRatingSend_UnsentClear_PutsTheOldRatingBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.ClearOwnerRating(requestId);

		game.CancelOwnerRatingSend(requestId).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public void CancelOwnerRatingSend_OtherRequest_ChangesNothing()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);

		game.CancelOwnerRatingSend(Guid.NewGuid()).ShouldBeFalse();

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBe(requestId);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void UndoOwnerRatingCancel_NothingNewerWasSaved_PutsTheSendBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.SetOwnerRating(new OwnerRating(9m), requestId);
		game.CancelOwnerRatingSend(requestId);

		game.UndoOwnerRatingCancel(requestId, 9m, OwnerValueSendState.Failed, 7m).ShouldBeTrue();

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBe(requestId);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.RatingKnownOnBgg.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public void UndoOwnerRatingCancel_ANewerSendHoldsTheGame_ChangesNothing()
	{
		var newer = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(5m, null, [], null), pendingRatingRequestId: newer);

		game.UndoOwnerRatingCancel(Guid.NewGuid(), 9m, OwnerValueSendState.Pending, 7m).ShouldBeFalse();
		game.KeepSentOwnerRating(9m).ShouldBeFalse();

		game.OwnerValues.Rating.ShouldBe(5m);
		game.PendingRatingRequestId.ShouldBe(newer);
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public void KeepSentOwnerRating_NoSendHoldsTheGame_ShowsTheSentRating()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));

		game.KeepSentOwnerRating(9m).ShouldBeTrue();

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

		game.MarkOwnerRatingSent(requestId).ShouldBeTrue();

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
			game.MarkOwnerRatingFailed(requestId);
		else
			game.MarkOwnerRatingWaiting(requestId);

		game.OwnerValues.Rating.ShouldBe(8m);
		game.OwnerValues.WeightVote.ShouldBe(3);
		game.OwnerValues.BestPlayerCounts.ShouldBe(["4"]);
		game.OwnerValues.AgeVote.ShouldBe(10);
	}
}