using GameCollection.Application.Commands;
using MediatR;

namespace BggIntegration.Application.Queries;

/// <summary>
/// Reads a BGG game as the add command that puts it on the shelf. An expansion links to its base game when that base game is on the shelf.
/// </summary>
public record GetBggAddPreviewQuery(int BggId) : IRequest<AddGameFromBggCommand?>;
