namespace BggIntegration.Infrastructure.Http;

public class BggWriteUnavailableException : BggWriteException
{
	public BggWriteUnavailableException(string step, string message, Exception? innerException = null)
		: base(step, message, innerException)
	{
	}
}
