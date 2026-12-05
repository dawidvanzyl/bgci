using BggIntegration.Application.Commands;
using BggIntegration.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
	private readonly IMediator _mediator;

	public SyncController(IMediator mediator)
	{
		_mediator = mediator;
	}

	[HttpPost("bgg")]
	public async Task<IActionResult> SyncBgg(CancellationToken cancellationToken)
	{
		var result = await _mediator.Send(new RequestBggSyncCommand(), cancellationToken);
		return result == RequestBggSyncResult.NotConfigured
			? BadRequest("BGG username is not configured.")
			: Accepted();
	}

	[HttpGet("status")]
	public async Task<IActionResult> GetSyncStatus(CancellationToken cancellationToken)
	{
		return Ok(await _mediator.Send(new GetSyncStatusQuery(), cancellationToken));
	}

	[HttpGet("bgg/status")]
	public async Task<IActionResult> GetBggSyncStatus(CancellationToken cancellationToken)
	{
		var status = await _mediator.Send(new GetBggSyncStatusQuery(), cancellationToken);
		return status is null ? NoContent() : Ok(status);
	}
}