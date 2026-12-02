namespace Jobs.Application;

public sealed class BggWriteAttemptException(string message, Exception innerException)
	: Exception(message, innerException);