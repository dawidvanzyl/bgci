namespace Jobs.Application.Models;

public enum BggJobOutcome
{
	Finished,
	WaitingForEarlierRequest,
	WaitingForBgg
}
