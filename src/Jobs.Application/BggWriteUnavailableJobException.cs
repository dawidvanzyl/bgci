namespace Jobs.Application;

public sealed class BggWriteUnavailableJobException : Exception
{
	public BggWriteUnavailableJobException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
