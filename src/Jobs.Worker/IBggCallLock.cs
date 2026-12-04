namespace Jobs.Worker;

public interface IBggCallLock
{
	Task<IDisposable> EnterAsync(CancellationToken cancellationToken = default);
}