namespace Jobs.Application.Abstractions;

public interface IBggSecretRedactor
{
	string Redact(string text);
}