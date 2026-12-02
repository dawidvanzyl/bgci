using Jobs.Application.Abstractions;

namespace Jobs.Application;

public sealed class BggSecretRedactor : IBggSecretRedactor
{
	private const string _mask = "***";

	private readonly (string Value, StringComparison Comparison)[] _values;

	public BggSecretRedactor(IEnumerable<string> secrets, IEnumerable<string> usernames)
	{
		// BGG usernames are not case-sensitive, so an echoed username can differ in case.
		_values = Masked(secrets, StringComparison.Ordinal)
			.Concat(Masked(usernames, StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(masked => masked.Value.Length)
			.ToArray();
	}

	public string Redact(string text)
	{
		foreach (var (value, comparison) in _values)
		{
			text = text.Replace(value, _mask, comparison);
		}

		return text;
	}

	private static IEnumerable<(string Value, StringComparison Comparison)> Masked(IEnumerable<string> values, StringComparison comparison) =>
		values
			.SelectMany(value => new[] { value, value.Trim() })
			.Where(value => !string.IsNullOrEmpty(value))
			.Distinct(StringComparer.FromComparison(comparison))
			.Select(value => (value, comparison));
}