using Hangfire.Common;
using Hangfire.States;
using Jobs.Worker.Jobs;

namespace Jobs.Worker;

internal sealed class WaitForBggFilter : JobFilterAttribute, IElectStateFilter
{
	public const int FilterOrder = 10;

	private readonly TimeSpan _delay;

	public WaitForBggFilter(TimeSpan delay)
	{
		_delay = delay;
		Order = FilterOrder;
	}

	public void OnStateElection(ElectStateContext context)
	{
		if (context.CandidateState is FailedState { Exception: WaitForBggException })
		{
			context.CandidateState = new ScheduledState(_delay)
			{
				Reason = "Waiting until BGG can be reached"
			};
		}
	}
}
