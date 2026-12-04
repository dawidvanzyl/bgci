namespace BggIntegration.Application.Exceptions;

public sealed class BggUnavailableException : Exception
{
	public BggUnavailableException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}