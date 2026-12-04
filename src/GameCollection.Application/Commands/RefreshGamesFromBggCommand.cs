using GameCollection.Application.DTOs;
using MediatR;

namespace GameCollection.Application.Commands;

public record RefreshGamesFromBggCommand(
	IReadOnlyList<BggGameRefresh> Games,
	DateTime RefreshedAt) : IRequest<RefreshGamesFromBggResult>;