using BggIntegration.Application.Models;
using BggIntegration.Application.Services;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using GameCollection.Application.Queries;
using MediatR;

namespace BggIntegration.Application.Queries;

public class SearchBggQueryHandler : IRequestHandler<SearchBggQuery, IReadOnlyList<BggSearchResult>>
{
	// One BGG thing call holds at most 20 ids
	private const int _idsPerDetailsCall = 20;

	// Each result needs its details, so a broad search stops at five thing calls
	private const int _maxResults = 100;

	private readonly IBggClient _bggClient;
	private readonly IMediator _mediator;
	private readonly BggSearchDetailsCache _cache;

	public SearchBggQueryHandler(IBggClient bggClient, IMediator mediator, BggSearchDetailsCache cache)
	{
		_bggClient = bggClient;
		_mediator = mediator;
		_cache = cache;
	}

	public async Task<IReadOnlyList<BggSearchResult>> Handle(SearchBggQuery request, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(request.Query))
		{
			return Array.Empty<BggSearchResult>();
		}

		var results = (await _bggClient.SearchAsync(request.Query, cancellationToken))
			.DistinctBy(r => r.BggId)
			.Take(_maxResults)
			.ToList();
		if (results.Count == 0)
		{
			return Array.Empty<BggSearchResult>();
		}

		// The shelf is read while BGG answers
		var shelfTask = ShelfBaseGameBggIdsAsync(cancellationToken);
		var details = await ReadDetailsAsync(results.Select(r => r.BggId).ToList(), cancellationToken);
		var shelfBaseGames = await shelfTask;

		return results
			.Where(r => details.ContainsKey(r.BggId))
			.Select(r => (Result: r, Details: details[r.BggId]))
			.Where(x => !x.Details.IsExpansion || x.Details.ParentBggIds.Any(shelfBaseGames.Contains))
			.Select(x => x.Result with { ThumbnailUrl = x.Details.ThumbnailUrl, IsExpansion = x.Details.IsExpansion })
			.ToList()
			.AsReadOnly();
	}

	/// <summary>
	/// The BGG search holds no images and does not say which result is an expansion, so thing calls read both. Details
	/// read before come from the cache, and the thing calls for the rest run side by side. A result that BGG leaves out of
	/// the thing answer cannot be checked, so the search leaves it out too.
	/// </summary>
	private async Task<Dictionary<int, BggSearchDetails>> ReadDetailsAsync(IReadOnlyList<int> ids, CancellationToken cancellationToken)
	{
		var details = new Dictionary<int, BggSearchDetails>();
		var missing = new List<int>();
		foreach (var id in ids)
		{
			if (_cache.TryGet(id, out var cached))
			{
				details[id] = cached;
			}
			else
			{
				missing.Add(id);
			}
		}

		var answers = await Task.WhenAll(missing
			.Chunk(_idsPerDetailsCall)
			.Select(chunk => _bggClient.GetGameDetailsBatchAsync(chunk, cancellationToken)));
		foreach (var (bggId, game) in answers.SelectMany(answer => answer))
		{
			var read = new BggSearchDetails(game.ThumbnailUrl ?? game.ImageUrl, game.ParentBggIds);
			_cache.Set(bggId, read);
			details[bggId] = read;
		}

		return details;
	}

	/// <summary>An expansion is offered only when one of its base games is on the shelf as a base game.</summary>
	private async Task<HashSet<int>> ShelfBaseGameBggIdsAsync(CancellationToken cancellationToken)
	{
		var games = await _mediator.Send(new GetAllGamesQuery(), cancellationToken);
		return games
			.Where(g => g.BggId.HasValue && g.ParentGameId is null)
			.Select(g => g.BggId!.Value)
			.ToHashSet();
	}
}
