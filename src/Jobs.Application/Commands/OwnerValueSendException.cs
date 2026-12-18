namespace Jobs.Application.Commands;

public sealed class OwnerValueSendException : Exception
{
	public OwnerValueSendException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
