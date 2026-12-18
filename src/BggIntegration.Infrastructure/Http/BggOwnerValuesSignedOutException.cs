namespace BggIntegration.Infrastructure.Http;

public sealed class BggOwnerValuesSignedOutException : BggWriteException
{
	public BggOwnerValuesSignedOutException(string message)
		: base(BggOwnerValuesReadException.ReadStep, message)
	{
	}
}
