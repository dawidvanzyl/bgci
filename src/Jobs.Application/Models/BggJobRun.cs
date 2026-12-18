namespace Jobs.Application.Models;

public sealed record BggJobRun(BggJobOutcome Outcome, BggWriteJobResult? Result)
{
	public static BggJobRun Waiting() => new(BggJobOutcome.WaitingForEarlierRequest, null);

	public static BggJobRun WaitingForBgg() => new(BggJobOutcome.WaitingForBgg, null);

	public static BggJobRun Finished(BggWriteJobResult result) => new(BggJobOutcome.Finished, result);
}