using BggIntegration.Domain.Interfaces;
using GameCollection.Application.Commands;
using GameCollection.Application.Queries;
using MediatR;

namespace BggIntegration.Application.Queries;

public class GetBggAddPreviewQueryHandler : IRequestHandler<GetBggAddPreviewQuery, AddGameFromBggCommand?>
{
	private readonly IBggClient _bggClient;
	private readonly IMediator _mediator;

	public GetBggAddPreviewQueryHandler(IBggClient bggClient, IMediator mediator)
	{
		_bggClient = bggClient;
		_mediator = mediator;
	}

	public async Task<AddGameFromBggCommand?> Handle(GetBggAddPreviewQuery request, CancellationToken cancellationToken)
	{
		var details = await _bggClient.GetGameDetailsAsync(request.BggId, cancellationToken);
		if (details is null)
		{
			return null;
		}

		var command = details.ToAddGameCommand();
		if (details.ParentBggIds.Count == 0)
		{
			return command;
		}

		// The same choice as the BGG sync: the first base game in the BGG order that is on the shelf
		var games = await _mediator.Send(new GetAllGamesQuery(), cancellationToken);
		var shelfByBggId = games
			.Where(g => g.BggId.HasValue && g.ParentGameId is null)
			.GroupBy(g => g.BggId!.Value)
			.ToDictionary(group => group.Key, group => group.First());
		var parent = details.ParentBggIds
			.Where(shelfByBggId.ContainsKey)
			.Select(id => shelfByBggId[id])
			.FirstOrDefault();

		return parent is null ? command : command with { ParentGameId = parent.Id };
	}
}
