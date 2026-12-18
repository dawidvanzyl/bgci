namespace Jobs.Application;

public sealed class OwnerValueRetryPolicy
{
	public static readonly IReadOnlyList<TimeSpan> DefaultDelays = [TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(300)];

	public static readonly TimeSpan DefaultSlowInterval = TimeSpan.FromHours(6);

	private readonly IReadOnlyList<TimeSpan> _delays;
	private readonly TimeSpan _slowInterval;

	public OwnerValueRetryPolicy(IReadOnlyList<TimeSpan> delays, TimeSpan slowInterval)
	{
		if (delays.Count == 0 || delays[0] <= TimeSpan.Zero)
			throw new ArgumentException("The retry delays must start above zero.", nameof(delays));

		for (var i = 1; i < delays.Count; i++)
		{
			if (delays[i] <= delays[i - 1])
				throw new ArgumentException("Each retry delay must be longer than the one before.", nameof(delays));
		}

		if (slowInterval <= delays[^1])
			throw new ArgumentException("The slow interval must be longer than the last retry delay.", nameof(slowInterval));

		_delays = delays;
		_slowInterval = slowInterval;
	}

	public static OwnerValueRetryPolicy Default { get; } = new(DefaultDelays, DefaultSlowInterval);

	public TimeSpan NextDelay(int retryCount) =>
		retryCount >= 0 && retryCount < _delays.Count ? _delays[retryCount] : _slowInterval;
}
