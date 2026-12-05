namespace Jobs.Infrastructure.Models;

internal sealed class BggRunRow
{
	public string JobType { get; set; } = default!;
	public string Payload { get; set; } = default!;
	public string Result { get; set; } = default!;
	public string? Error { get; set; }
	public DateTime StartedAt { get; set; }
	public DateTime EndedAt { get; set; }
}