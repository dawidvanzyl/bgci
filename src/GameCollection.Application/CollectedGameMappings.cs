using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Application;

public static class CollectedGameMappings
{
	public static CollectedGameDto ToDto(this CollectedGame game) =>
		new(
			Id: game.Id.Value,
			Name: game.Name.Value,
			Year: game.Year,
			Description: game.Description,
			MinPlayers: game.PlayerCount?.Min,
			MaxPlayers: game.PlayerCount?.Max,
			PlayTimeMinutes: game.PlayTime?.Minutes,
			MinPlayTimeMinutes: game.MinPlayTimeMinutes,
			MaxPlayTimeMinutes: game.MaxPlayTimeMinutes,
			BggRating: game.BggRating?.Value,
			BggWeight: game.BggWeight?.Value,
			MinAge: game.MinAge,
			BestPlayerCountMin: game.BestPlayerCountMin,
			BestPlayerCountMax: game.BestPlayerCountMax,
			CoverImageUrl: game.CoverImageUrl?.ToString(),
			Categories: game.Categories.ToList(),
			Mechanics: game.Mechanics.ToList(),
			Designers: game.Designers.ToList(),
			Artists: game.Artists.ToList(),
			Publishers: game.Publishers.ToList(),
			Subdomains: game.Subdomains.ToList(),
			BggId: game.BggId?.Value,
			AddedAt: game.AddedAt,
			UpdatedAt: game.UpdatedAt,
			IsBggSourced: game.IsBggSourced,
			ParentGameId: game.ParentGameId?.Value,
			ExpansionCount: game.ExpansionCount,
			BggStatus: game.BggStatus?.ToText(),
			BggRatingCount: game.BggRatingCount?.Value,
			LastChangedAt: game.LastChangedAt,
			BggBestPlayerCounts: game.BggBestPlayerCounts.ToList(),
			BggCommunityAge: game.BggCommunityAge,
			OwnerRating: game.OwnerValues.Rating,
			OwnerWeightVote: game.OwnerValues.WeightVote,
			OwnerBestPlayerCounts: game.OwnerValues.BestPlayerCounts.ToList(),
			OwnerAgeVote: game.OwnerValues.AgeVote,
			OwnerRatingStatus: game.RatingSendState switch
			{
				null => null,
				OwnerValueSendState.Failed => BggStatusNames.Failed,
				_ => BggStatusNames.Pending
			},
			OwnerRatingWaitsForBgg: game.RatingSendState == OwnerValueSendState.WaitingForBgg,
			OwnerWeightStatus: game.WeightSendState switch
			{
				null => null,
				OwnerValueSendState.Failed => BggStatusNames.Failed,
				_ => BggStatusNames.Pending
			},
			OwnerWeightWaitsForBgg: game.WeightSendState == OwnerValueSendState.WaitingForBgg,
			OwnerAgeStatus: game.AgeSendState switch
			{
				null => null,
				OwnerValueSendState.Failed => BggStatusNames.Failed,
				_ => BggStatusNames.Pending
			},
			OwnerAgeWaitsForBgg: game.AgeSendState == OwnerValueSendState.WaitingForBgg
		);

	public static string ToText(this BggStatus status) => status switch
	{
		BggStatus.Pending => BggStatusNames.Pending,
		BggStatus.Sent => BggStatusNames.Sent,
		BggStatus.Failed => BggStatusNames.Failed,
		_ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
	};
}