namespace Jobs.Application;

public sealed class BggOwnerValuesUnreadableException : Exception
{
	public BggOwnerValuesUnreadableException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
