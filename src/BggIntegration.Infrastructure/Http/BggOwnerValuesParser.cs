using BggIntegration.Infrastructure.Constants;
using System.Globalization;
using System.Text.Json;

namespace BggIntegration.Infrastructure.Http;

public static class BggOwnerValuesParser
{
	private const decimal MinimumRating = 1m;
	private const decimal MaximumRating = 10m;

	public static decimal? ParseRating(string body)
	{
		using var document = ParseJson(body, () => new BggOwnerValuesReadException("The collection item answer is not JSON."));
		if (document.RootElement.ValueKind != JsonValueKind.Object
			|| !document.RootElement.TryGetProperty("item", out var item)
			|| item.ValueKind != JsonValueKind.Object)
		{
			throw new BggOwnerValuesReadException("The collection item answer has no item.");
		}

		if (!item.TryGetProperty("rating", out var rating) || rating.ValueKind == JsonValueKind.Null)
		{
			return null;
		}

		var value = rating.ValueKind switch
		{
			JsonValueKind.Number when rating.TryGetDecimal(out var number) => number,
			JsonValueKind.String when string.Equals(rating.GetString()?.Trim(), "N/A", StringComparison.OrdinalIgnoreCase) => 0m,
			JsonValueKind.String when decimal.TryParse(rating.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
			_ => throw new BggOwnerValuesReadException("The collection item rating is not a number."),
		};

		return value == 0
			? null
			: value is >= MinimumRating and <= MaximumRating
				? value
				: throw new BggOwnerValuesReadException("The collection item rating is outside 1 to 10.");
	}

	public static string ParsePollId(string view)
	{
		using var document = ParseJson(view, () => new BggOwnerValuesSignedOutException("The poll answer is not JSON, so the session is signed out."));
		return document.RootElement.ValueKind == JsonValueKind.Object
			&& document.RootElement.TryGetProperty("poll", out var poll)
			&& poll.ValueKind == JsonValueKind.Object
			&& poll.TryGetProperty("pollid", out var pollId)
			&& IdText(pollId) is { Length: > 0 } text
				? text
				: throw new BggOwnerValuesSignedOutException("The poll answer has no poll, so the session is signed out.");
	}

	public static int? ParseWeightVote(string results)
	{
		var poll = ReadResults(results);
		return SingleColumn(poll.Answers.Where(a => a.Row == BggOwnerPollIds.WeightRow), BggOwnerPollIds.WeightColumns);
	}

	public static int? ParseAgeVote(string results)
	{
		var poll = ReadResults(results);
		return SingleColumn(poll.Answers.Where(a => a.Row == BggOwnerPollIds.MinimumAgeRow), BggOwnerPollIds.MinimumAgeColumns);
	}

	public static int? ParseMaximumAge(string results)
	{
		var poll = ReadResults(results);
		return SingleColumn(poll.Answers.Where(a => a.Row == BggOwnerPollIds.MaximumAgeRow), BggOwnerPollIds.MaximumAgeColumns);
	}

	public static List<string> ParseBestPlayerCounts(string results)
	{
		var poll = ReadResults(results);
		var best = new HashSet<long>();
		foreach (var answer in poll.Answers)
		{
			if (answer.Column is not (BggOwnerPollIds.BestColumn or BggOwnerPollIds.RecommendedColumn or BggOwnerPollIds.NotRecommendedColumn))
			{
				throw new BggOwnerValuesReadException($"The player count answer has an unknown column {answer.Column}.");
			}

			if (answer.Column == BggOwnerPollIds.BestColumn)
			{
				best.Add(answer.Row);
			}
		}

		return best.Any(row => !poll.Rows.ContainsKey(row))
			? throw new BggOwnerValuesReadException("A best player count row is not in the poll rows.")
			: poll.Rows.Where(row => best.Contains(row.Key)).Select(row => row.Value).ToList();
	}

	private static int? SingleColumn(IEnumerable<PollAnswer> answers, IReadOnlyDictionary<long, int> columns)
	{
		int? vote = null;
		foreach (var answer in answers)
		{
			var value = columns.TryGetValue(answer.Column, out var known)
				? known
				: throw new BggOwnerValuesReadException($"The poll answer has an unknown column {answer.Column}.");
			vote ??= value;
		}

		return vote;
	}

	private static PollResults ReadResults(string body)
	{
		using var document = ParseJson(body, () => new BggOwnerValuesSignedOutException("The poll results answer is not JSON, so the session is signed out."));
		if (document.RootElement.ValueKind != JsonValueKind.Object
			|| !document.RootElement.TryGetProperty("pollquestions", out var questions)
			|| questions.ValueKind != JsonValueKind.Array)
		{
			throw new BggOwnerValuesSignedOutException("The poll results answer has no pollquestions, so the session is signed out.");
		}

		var answers = new List<PollAnswer>();
		var rows = new Dictionary<long, string>();
		foreach (var question in questions.EnumerateArray())
		{
			if (!question.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Object)
			{
				throw new BggOwnerValuesReadException("A poll question has no results.");
			}

			if (results.TryGetProperty("answers", out var answerList) && answerList.ValueKind == JsonValueKind.Array)
			{
				answers.AddRange(answerList.EnumerateArray().Select(answer => new PollAnswer(
					Id(answer, "choiceidrow"),
					Id(answer, "choiceidcolumn"))));
			}

			if (results.TryGetProperty("question", out var detail)
				&& detail.ValueKind == JsonValueKind.Object
				&& detail.TryGetProperty("choicesr", out var choices)
				&& choices.ValueKind == JsonValueKind.Array)
			{
				foreach (var choice in choices.EnumerateArray())
				{
					var text = choice.TryGetProperty("choicetext", out var choiceText) ? IdText(choiceText) : null;
					rows[Id(choice, "choiceid")] = text ?? throw new BggOwnerValuesReadException("A poll row has no text.");
				}
			}
		}

		return new PollResults(answers, rows);
	}

	private static long Id(JsonElement element, string property) =>
		element.ValueKind == JsonValueKind.Object
			&& element.TryGetProperty(property, out var value)
			&& long.TryParse(IdText(value), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
				? id
				: throw new BggOwnerValuesReadException($"A poll entry has no numeric {property}.");

	private static string? IdText(JsonElement value) => value.ValueKind switch
	{
		JsonValueKind.String => value.GetString()?.Trim(),
		JsonValueKind.Number => value.GetRawText(),
		_ => null,
	};

	private static JsonDocument ParseJson(string body, Func<Exception> onInvalid)
	{
		try
		{
			return JsonDocument.Parse(body);
		}
		catch (JsonException)
		{
			throw onInvalid();
		}
	}

	private sealed record PollAnswer(long Row, long Column);

	private sealed record PollResults(List<PollAnswer> Answers, Dictionary<long, string> Rows);
}