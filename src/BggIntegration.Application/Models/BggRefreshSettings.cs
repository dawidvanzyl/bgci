namespace BggIntegration.Application.Models;

public sealed class BggRefreshSettings
{
	/// <summary>The wait between two batch reads from BGG. BGG did not throttle calls this far apart.</summary>
	public double BatchDelaySeconds { get; set; } = 5.5;
}