using BggIntegration.Application.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BggIntegration.Infrastructure;

/// <summary>
/// Keeps the BGG availability state current. It probes often while BGG is down and rarely while it is up.
/// </summary>
internal sealed class BggBackgroundService : BackgroundService
{
	private static readonly TimeSpan _healthCheckIntervalWhenDown = TimeSpan.FromMinutes(2);
	private static readonly TimeSpan _healthCheckIntervalWhenUp = TimeSpan.FromMinutes(15);

	private readonly IBggAvailabilityService _availability;
	private readonly ILogger<BggBackgroundService> _logger;

	public BggBackgroundService(IBggAvailabilityService availability, ILogger<BggBackgroundService> logger)
	{
		_availability = availability;
		_logger = logger;
	}

	protected override Task ExecuteAsync(CancellationToken stoppingToken) => RunHealthCheckLoopAsync(stoppingToken);

	private async Task RunHealthCheckLoopAsync(CancellationToken ct)
	{
		// Probe immediately on startup so availability state is known before the first request
		await RunProbeAsync(ct);

		while (!ct.IsCancellationRequested)
		{
			// Task.Delay rather than PeriodicTimer because the interval is adaptive:
			// 2 min while BGG is down (fast recovery), 15 min while up (reduce traffic).
			// PeriodicTimer does not support changing its interval after construction.
			var delay = _availability.IsAvailable
				? _healthCheckIntervalWhenUp
				: _healthCheckIntervalWhenDown;

			try
			{
				await Task.Delay(delay, ct);
			}
			catch (OperationCanceledException)
			{
				// Application is shutting down
				return;
			}

			await RunProbeAsync(ct);
		}
	}

	private async Task RunProbeAsync(CancellationToken ct)
	{
		try
		{
			await _availability.ProbeAsync(ct);
		}
		catch (OperationCanceledException)
		{
			// Application is shutting down
		}
		catch (Exception ex)
		{
			// Probe failures are non-fatal — the next iteration will retry
			_logger.LogWarning(ex, "BGG availability probe encountered an unexpected error.");
		}
	}
}