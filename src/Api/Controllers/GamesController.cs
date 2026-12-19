using Api.Requests;
using Api.Responses;
using GameCollection.Application;
using GameCollection.Application.Abstractions;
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

	[HttpPut("{id:guid}/owner-values/rating")]
	public async Task<IActionResult> SetRating(
		Guid id,
		[FromBody] SetRatingRequest request,
		CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new SetOwnerRatingCommand(id, request.Rating), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new RatingRefusal(RatingRefusal.HandGame));
		}
		catch (InvalidOwnerRatingException)
		{
			return Conflict(new RatingRefusal(RatingRefusal.InvalidRating));
		}
	}

	[HttpDelete("{id:guid}/owner-values/rating")]
	public async Task<IActionResult> ClearRating(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new ClearOwnerRatingCommand(id), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new RatingRefusal(RatingRefusal.HandGame));
		}
	}

	[HttpPost("{id:guid}/owner-values/rating/retry")]
	public async Task<IActionResult> RetryRating(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new RetryOwnerValueSendCommand(id, OwnerValueSendKind.Rating), cancellationToken);
			return Accepted();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new RatingRefusal(RatingRefusal.NothingToSend));
		}
	}

	[HttpPost("{id:guid}/owner-values/rating/cancel")]
	public async Task<IActionResult> CancelRating(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new CancelOwnerValueSendCommand(id, OwnerValueSendKind.Rating), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new RatingRefusal(RatingRefusal.NothingToSend));
		}
	}

	[HttpPut("{id:guid}/owner-values/weight")]
	public async Task<IActionResult> SetWeightVote(
		Guid id,
		[FromBody] SetWeightVoteRequest request,
		CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new SetOwnerWeightVoteCommand(id, request.WeightVote), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new WeightVoteRefusal(WeightVoteRefusal.HandGame));
		}
		catch (InvalidOwnerWeightVoteException)
		{
			return Conflict(new WeightVoteRefusal(WeightVoteRefusal.InvalidWeightVote));
		}
	}

	[HttpDelete("{id:guid}/owner-values/weight")]
	public async Task<IActionResult> ClearWeightVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new ClearOwnerWeightVoteCommand(id), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new WeightVoteRefusal(WeightVoteRefusal.HandGame));
		}
	}

	[HttpPost("{id:guid}/owner-values/weight/retry")]
	public async Task<IActionResult> RetryWeightVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new RetryOwnerValueSendCommand(id, OwnerValueSendKind.Weight), cancellationToken);
			return Accepted();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new WeightVoteRefusal(WeightVoteRefusal.NothingToSend));
		}
	}

	[HttpPost("{id:guid}/owner-values/weight/cancel")]
	public async Task<IActionResult> CancelWeightVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new CancelOwnerValueSendCommand(id, OwnerValueSendKind.Weight), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new WeightVoteRefusal(WeightVoteRefusal.NothingToSend));
		}
	}

	[HttpPut("{id:guid}/owner-values/age")]
	public async Task<IActionResult> SetAgeVote(
		Guid id,
		[FromBody] SetAgeVoteRequest request,
		CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new SetOwnerAgeVoteCommand(id, request.AgeVote), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.HandGame));
		}
		catch (InvalidOwnerAgeVoteException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.InvalidAgeVote));
		}
	}

	[HttpDelete("{id:guid}/owner-values/age")]
	public async Task<IActionResult> ClearAgeVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new ClearOwnerAgeVoteCommand(id), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (OwnerValueNeedsBggGameException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.HandGame));
		}
	}

	[HttpPost("{id:guid}/owner-values/age/retry")]
	public async Task<IActionResult> RetryAgeVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new RetryOwnerValueSendCommand(id, OwnerValueSendKind.Age), cancellationToken);
			return Accepted();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.NothingToSend));
		}
	}

	[HttpPost("{id:guid}/owner-values/age/cancel")]
	public async Task<IActionResult> CancelAgeVote(Guid id, CancellationToken cancellationToken)
	{
		try
		{
			await _mediator.Send(new CancelOwnerValueSendCommand(id, OwnerValueSendKind.Age), cancellationToken);
			return NoContent();
		}
		catch (KeyNotFoundException)
		{
			return NotFound();
		}
		catch (NothingToSendException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.NothingToSend));
		}
		catch (AgeVoteNotCancellableException)
		{
			return Conflict(new AgeVoteRefusal(AgeVoteRefusal.ClearReachedBgg));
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