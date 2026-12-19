using GameCollection.Domain.ValueObjects;
using GameCollection.Testing.Factories;
using Shouldly;
using Xunit;

namespace GameCollection.Domain.Tests.Aggregates;

public sealed class CollectedGameOwnerAgeVoteTests
{
	private static readonly DateTime _importedAt = new(2026, 12, 18, 4, 30, 0, DateTimeKind.Utc);

	[Fact]
	[Trait("AC", "195UC3")]
	public void SetOwnerAgeVote_NothingUnsent_KeepsTheVoteBggHoldsAndStartsPending()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 8));

		game.SetOwnerAgeVote(new OwnerAgeVote(12), requestId);

		game.OwnerValues.AgeVote.ShouldBe(12);
		game.AgeKnownOnBgg.ShouldBe(8);
		game.PendingAgeRequestId.ShouldBe(requestId);
		game.AgeSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void SetOwnerAgeVote_AnotherSaveWhileUnsent_KeepsTheFirstKnownVote()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 8));
		game.SetOwnerAgeVote(new OwnerAgeVote(12), Guid.NewGuid());

		game.SetOwnerAgeVote(new OwnerAgeVote(14), Guid.NewGuid());

		game.AgeKnownOnBgg.ShouldBe(8);
		game.OwnerValues.AgeVote.ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public void ClearOwnerAgeVote_NothingUnsent_KeepsTheVoteBggHoldsAndStartsPending()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 8));

		game.ClearOwnerAgeVote(Guid.NewGuid());

		game.OwnerValues.AgeVote.ShouldBeNull();
		game.AgeKnownOnBgg.ShouldBe(8);
		game.AgeSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void SetOwnerAgeVote_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();

		Should.Throw<InvalidOperationException>(() => game.SetOwnerAgeVote(new OwnerAgeVote(8), Guid.NewGuid()));
		Should.Throw<InvalidOperationException>(() => game.ClearOwnerAgeVote(Guid.NewGuid()));
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void SetOwnerAgeVote_WhileAWeightVoteIsUnsent_LeavesTheWeightSendAlone()
	{
		var weightRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));
		game.SetOwnerWeightVote(new OwnerWeightVote(4), weightRequest);

		game.SetOwnerAgeVote(new OwnerAgeVote(10), Guid.NewGuid());

		game.PendingWeightRequestId.ShouldBe(weightRequest);
		game.WeightKnownOnBgg.ShouldBe(2);
		game.OwnerValues.WeightVote.ShouldBe(4);
		game.OwnerValues.AgeVote.ShouldBe(10);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public void MarkOwnerValueSent_Age_ClearsOnlyTheAgeSend()
	{
		var ageRequest = Guid.NewGuid();
		var weightRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerWeightVote(new OwnerWeightVote(3), weightRequest);
		game.SetOwnerAgeVote(new OwnerAgeVote(10), ageRequest);

		var marked = game.MarkOwnerValueSent(OwnerValueKind.Age, ageRequest);

		marked.ShouldBeTrue();
		game.PendingAgeRequestId.ShouldBeNull();
		game.AgeSendState.ShouldBeNull();
		game.AgeKnownOnBgg.ShouldBeNull();
		game.OwnerValues.AgeVote.ShouldBe(10);
		game.PendingWeightRequestId.ShouldBe(weightRequest);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public void MarkOwnerValueSent_AgeWithTheWeightRequestId_ChangesNothing()
	{
		var weightRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerWeightVote(new OwnerWeightVote(3), weightRequest);
		game.SetOwnerAgeVote(new OwnerAgeVote(10), Guid.NewGuid());

		game.MarkOwnerValueSent(OwnerValueKind.Age, weightRequest).ShouldBeFalse();

		game.AgeSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public void MarkOwnerValueFailed_Age_SetsFailedAndKeepsTheVote()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerAgeVote(new OwnerAgeVote(10), requestId);

		game.MarkOwnerValueFailed(OwnerValueKind.Age, requestId).ShouldBeTrue();

		game.AgeSendState.ShouldBe(OwnerValueSendState.Failed);
		game.OwnerValues.AgeVote.ShouldBe(10);
		game.WeightSendState.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public void CancelOwnerValueSend_Age_PutsBackTheVoteBggHoldsAndKeepsTheWeightVote()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], 8));
		game.SetOwnerAgeVote(new OwnerAgeVote(12), requestId);
		game.SetOwnerWeightVote(new OwnerWeightVote(4), Guid.NewGuid());

		var cancelled = game.CancelOwnerValueSend(OwnerValueKind.Age, requestId);

		cancelled.ShouldBeTrue();
		game.OwnerValues.AgeVote.ShouldBe(8);
		game.OwnerValues.WeightVote.ShouldBe(4);
		game.PendingAgeRequestId.ShouldBeNull();
		game.AgeKnownOnBgg.ShouldBeNull();
		game.PendingWeightRequestId.ShouldNotBeNull();
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void RestoreSend_AgeSnapshot_PutsBackTheWholeNumbersAndLeavesTheWeightVote()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, 3, [], 10),
			pendingAgeRequestId: older,
			ageSendState: OwnerValueSendState.Failed,
			ageKnownOnBgg: 6);
		var snapshot = game.TakeSendSnapshot(OwnerValueKind.Age);
		game.SetOwnerAgeVote(new OwnerAgeVote(14), Guid.NewGuid());

		game.RestoreSend(snapshot);

		game.OwnerValues.AgeVote.ShouldBe(10);
		game.PendingAgeRequestId.ShouldBe(older);
		game.AgeSendState.ShouldBe(OwnerValueSendState.Failed);
		game.AgeKnownOnBgg.ShouldBe(6);
		game.OwnerValues.WeightVote.ShouldBe(3);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void TakeSendSnapshot_Age_KeepsTheValueInItsOwnType()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 10));

		var age = game.TakeSendSnapshot(OwnerValueKind.Age).ShouldBeOfType<AgeSendSnapshot>();

		age.AgeVote.ShouldBe(10);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public void UndoOwnerValueCancelAndKeepSent_Age_FollowTheSameGuardsAsTheWeightVote()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 8));
		game.SetOwnerAgeVote(new OwnerAgeVote(14), requestId);
		var snapshot = game.TakeSendSnapshot(OwnerValueKind.Age);
		game.CancelOwnerValueSend(OwnerValueKind.Age, requestId);

		game.UndoOwnerValueCancel(requestId, snapshot).ShouldBeTrue();

		game.OwnerValues.AgeVote.ShouldBe(14);
		game.PendingAgeRequestId.ShouldBe(requestId);
		game.KeepSentOwnerValue(snapshot).ShouldBeFalse();
		game.CancelOwnerValueSend(OwnerValueKind.Age, requestId);
		game.KeepSentOwnerValue(snapshot).ShouldBeTrue();
		game.OwnerValues.AgeVote.ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void ImportOwnerValues_AgeUnsent_KeepsTheVoteAndRecordsTheImportedOneAsKnown()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		game.SetOwnerAgeVote(new OwnerAgeVote(14), Guid.NewGuid());

		game.ImportOwnerValues(new OwnerValues(6m, null, [], 8), _importedAt);

		game.OwnerValues.AgeVote.ShouldBe(14);
		game.AgeKnownOnBgg.ShouldBe(8);
		game.OwnerValues.Rating.ShouldBe(6m);
		game.ImportedOwnerValues.AgeVote.ShouldBe(8);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public void ImportOwnerValues_NothingUnsent_TakesTheImportedAgeVote()
	{
		var game = CollectedGameFactory.CreateStoredBgg();

		game.ImportOwnerValues(new OwnerValues(null, null, [], 12), _importedAt);

		game.OwnerValues.AgeVote.ShouldBe(12);
	}
}
