namespace BggIntegration.Infrastructure.Http;

public sealed class BggOwnerValuesReadException : BggWriteException
{
	public const string ReadStep = "owner values read";

	public BggOwnerValuesReadException(string message, Exception? innerException = null)
		: base(ReadStep, message, innerException)
	{
	}
}
