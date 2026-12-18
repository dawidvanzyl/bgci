namespace Jobs.Worker.Jobs;

internal sealed class WaitForBggException : Exception
{
	public WaitForBggException(Guid requestId)
		: base($"BGG write request {requestId} waits until BGG can be reached.")
	{
	}
}
