using Api.Requests;
using Api.Responses;
using GameCollection.Application;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GamesController : ControllerBase
{
	private readonly IMediator _mediator;

	public GamesController(IMediator mediator)
	{
		_mediator = mediator;
	}

	[HttpGet]
	public async Task<ActionResult<IReadOnlyList<CollectedGameDto>>> GetAll(CancellationToken cancellationToken)
	{
		var games = await _mediator.Send(new GetAllGamesQuery(), cancellationToken);
		return Ok(games);
	}

	[HttpGet("{id:guid}")]
	public async Task<ActionResult<CollectedGameDto>> GetById(Guid id, CancellationToken cancellationToken)
	{
		var game = await _mediator.Send(new GetGameByIdQuery(id), cancellationToken);
		return game is null
			? NotFound()
			: Ok(game);
	}

	[HttpGet("{id:guid}/history")]
	public async Task<ActionResult<IReadOnlyList<MetricSnapshotDto>>> GetHistory(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			var history = await _mediator.Send(new GetGameHistoryQuery(id), cancellationToken);
			return Ok(history);
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
	}

	[HttpPost]
	public async Task<ActionResult<Guid>> AddManually(
		[FromBody] AddGameManuallyCommand command,
		CancellationToken cancellationToken)
	{
		var id = await _mediator.Send(command, cancellationToken);
		return CreatedAtAction(nameof(GetById), new { id }, id);
	}

	[HttpPost("from-bgg")]
	public async Task<ActionResult<AddGameFromBggResult>> AddFromBgg(
		[FromBody] AddGameFromBggRequest request,
		CancellationToken cancellationToken)
	{
		var command = new AddGameFromBggCommand(
			request.Name,
			request.Year,
			request.Description,
			request.MinPlayers,
			request.MaxPlayers,
			request.PlayTimeMinutes,
			request.MinPlayTimeMinutes,
			request.MaxPlayTimeMinutes,
			request.BggRating,
			request.BggWeight,
			request.MinAge,
			request.BestPlayerCountMin,
			request.BestPlayerCountMax,
			request.CoverImageUrl,
			request.Categories,
			request.Mechanics,
			request.Designers,
			request.Artists,
			request.Publishers,
			request.Subdomains,
			request.BggId,
			SkipBggWrite: false,
			ParentGameId: request.ParentGameId,
			BggRatingCount: request.BggRatingCount,
			BggRank: request.BggRank,
			BggBestPlayerCounts: request.BggBestPlayerCounts,
			BggCommunityAge: request.BggCommunityAge);
		try
		{
			var result = await _mediator.Send(command, cancellationToken);
			return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
		}
		catch (BggRemoveNotFinishedException)
		{
			return Conflict(new AddGameFromBggRefusal(AddGameFromBggRefusal.BggRemoveNotFinished));
		}
	}

	[HttpPut("{id:guid}")]
	public async Task<IActionResult> Update(
		Guid id,
		[FromBody] UpdateGameRequest request,
		CancellationToken cancellationToken)
	{
		var command = new UpdateGameCommand(
			id,
			request.Name,
			request.Year,
			request.Description,
			request.MinPlayers,
			request.MaxPlayers,
			request.PlayTimeMinutes,
			request.MinPlayTimeMinutes,
			request.MaxPlayTimeMinutes,
			request.BggRating,
			request.BggWeight,
			request.MinAge,
			request.BestPlayerCountMin,
			request.BestPlayerCountMax,
			request.CoverImageUrl,
			request.Categories,
			request.Mechanics,
			request.Designers,
			request.Artists,
			request.Publishers,
			request.Subdomains
		);

		try
		{
			await _mediator.Send(command, cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (BggGameReadOnlyException)
		{
			return Conflict(new UpdateGameRefusal(UpdateGameRefusal.BggGameReadOnly));
		}
	}

	[HttpDelete("{id:guid}")]
	public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new DeleteGameCommand(id), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
	}
}