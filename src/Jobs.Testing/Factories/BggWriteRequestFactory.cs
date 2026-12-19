using Jobs.Application.Models;

namespace Jobs.Testing.Factories;

public static class BggWriteRequestFactory
{
	public const int DefaultBggId = 13;

	public static BggWriteRequest CreateAdd(
		Guid? id = null,
		Guid? gameId = null,
		int bggId = DefaultBggId,
		string name = "Catan",
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Add,
			bggId,
			gameId ?? Guid.NewGuid(),
			name,
			null,
			"owner",
			status,
			attempts,
			null);
	}

	public static BggWriteRequest CreateTestAdd(
		Guid? id = null,
		int bggId = DefaultBggId,
		string name = "Action Test",
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Add,
			bggId,
			null,
			name,
			null,
			"test",
			status,
			attempts,
			null);
	}

	public static BggWriteRequest CreateTestRemove(
		Guid? id = null,
		long collectionItemId = 555,
		BggWriteRequestStatus status = BggWriteRequestStatus.Sent)
	{
		return CreateRemove(id: id, collectionItemId: collectionItemId, status: status) with { GameId = null, Account = "test" };
	}

	public static BggWriteRequest CreateTestRating(
		Guid? id = null,
		long collectionItemId = 555,
		decimal? rating = 7.5m,
		BggWriteRequestStatus status = BggWriteRequestStatus.Sent)
	{
		return CreateRating(id: id, collectionItemId: collectionItemId, rating: rating, status: status) with { GameId = null, Account = "test" };
	}

	public static BggWriteRequest CreateRemove(
		Guid? id = null,
		Guid? gameId = null,
		int bggId = DefaultBggId,
		long? collectionItemId = null,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Remove,
			bggId,
			gameId ?? Guid.NewGuid(),
			string.Empty,
			collectionItemId,
			"owner",
			status,
			attempts,
			null);
	}

	public static BggWriteRequest CreateRating(
		Guid? id = null,
		Guid? gameId = null,
		int bggId = DefaultBggId,
		long? collectionItemId = null,
		decimal? rating = 8.5m,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Rating,
			bggId,
			gameId ?? Guid.NewGuid(),
			string.Empty,
			collectionItemId,
			"owner",
			status,
			attempts,
			rating);
	}

	public static BggWriteRequest CreateWeightVote(
		Guid? id = null,
		Guid? gameId = null,
		int bggId = DefaultBggId,
		int? weightVote = 3,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Weight,
			bggId,
			gameId ?? Guid.NewGuid(),
			string.Empty,
			null,
			"owner",
			status,
			attempts,
			null,
			weightVote);
	}

	public static BggWriteRequest CreateAgeVote(
		Guid? id = null,
		Guid? gameId = null,
		int bggId = DefaultBggId,
		int? ageVote = 10,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0,
		int? keptMaximumAge = null,
		bool maximumAgeRead = false)
	{
		return new BggWriteRequest(
			id ?? Guid.NewGuid(),
			BggWriteKind.Age,
			bggId,
			gameId ?? Guid.NewGuid(),
			string.Empty,
			null,
			"owner",
			status,
			attempts,
			null,
			null,
			ageVote,
			keptMaximumAge,
			maximumAgeRead || keptMaximumAge is not null);
	}

	public static BggWriteRequest CreateTestAgeVote(
		Guid? id = null,
		int? ageVote = 10,
		BggWriteRequestStatus status = BggWriteRequestStatus.Sent)
	{
		return CreateAgeVote(id: id, ageVote: ageVote, status: status) with { GameId = null, Account = "test" };
	}

	public static BggWriteRequest CreateTestWeightVote(
		Guid? id = null,
		int? weightVote = 3,
		BggWriteRequestStatus status = BggWriteRequestStatus.Sent)
	{
		return CreateWeightVote(id: id, weightVote: weightVote, status: status) with { GameId = null, Account = "test" };
	}
}