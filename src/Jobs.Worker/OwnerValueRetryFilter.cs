using Hangfire.Common;
using Hangfire.States;
using Jobs.Application;
using Jobs.Application.Commands;

namespace Jobs.Worker;

internal sealed class OwnerValueRetryFilter : JobFilterAttribute, IElectStateFilter
{
	public const int FilterOrder = 15;

	private const string RetryCountParameter = "RetryCount";

	private readonly OwnerValueRetryPolicy _policy;

	public OwnerValueRetryFilter(OwnerValueRetryPolicy policy)
	{
		_policy = policy;
		Order = FilterOrder;
	}

	public void OnStateElection(ElectStateContext context)
	{
		if (context.CandidateState is not FailedState { Exception: OwnerValueSendException })
			return;

		var retryCount = context.GetJobParameter<int>(RetryCountParameter);
		context.SetJobParameter(RetryCountParameter, retryCount + 1);
		context.CandidateState = new ScheduledState(_policy.NextDelay(retryCount))
		{
			Reason = $"Retry {retryCount + 1} of an owner value that BGG did not take"
		};
	}
}
