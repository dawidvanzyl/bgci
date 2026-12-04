namespace Jobs.Worker;

public sealed class BggCallLock : IBggCallLock, IDisposable
{
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken = default)
	{
		await _semaphore.WaitAsync(cancellationToken);
		return new Exit(_semaphore);
	}

	public void Dispose() => _semaphore.Dispose();

	private sealed class Exit : IDisposable
	{
		private readonly SemaphoreSlim _semaphore;
		private int _disposed;

		public Exit(SemaphoreSlim semaphore)
		{
			_semaphore = semaphore;
		}

		public void Dispose()
		{
			if (Interlocked.Exchange(ref _disposed, 1) == 0)
			{
				_semaphore.Release();
			}
		}
	}
}