using GameCollection.Application.Commands;

namespace GameCollection.Testing.Factories;

/// <summary>
/// Builds a valid <see cref="UpdateGameCommand"/>. Optional fields default to <c>null</c>.
/// </summary>
public static class UpdateGameCommandFactory
{
	public static UpdateGameCommand Create(
		Guid id,
		string name = "Catan Edited",
		int? playTimeMinutes = 15,
		decimal? bggRating = null)
	{
		return new UpdateGameCommand(
			Id: id,
			Name: name,
			Year: null,
			Description: null,
			MinPlayers: null,
			MaxPlayers: null,
			PlayTimeMinutes: playTimeMinutes,
			MinPlayTimeMinutes: null,
			MaxPlayTimeMinutes: null,
			BggRating: bggRating,
			BggWeight: null,
			MinAge: null,
			BestPlayerCountMin: null,
			BestPlayerCountMax: null,
			CoverImageUrl: null,
			Categories: null,
			Mechanics: null,
			Designers: null,
			Artists: null,
			Publishers: null,
			Subdomains: null);
	}
}