using BggIntegration.Domain.Models;
using BggIntegration.Infrastructure.Constants;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace BggIntegration.Infrastructure.Http;

public sealed partial class BggWriteHttpClient : IBggWriteClient
{
	private const string LoginStep = "login";
	private const string AddStep = "add";
	private const string RemoveStep = "remove";
	private const string RatingStep = "rating";
	private const string WeightVoteStep = "weight vote";
	private const string AgeVoteStep = "age vote";
	private const string LookupStep = "collection item id lookup";
	private const int LookupAttempts = 5;
	private const int SummaryLength = 200;
	private const string Redacted = "***";

	private readonly HttpClient _http;
	private readonly BggSession _session;
	private readonly BggSettings _settings;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<BggWriteHttpClient> _logger;

	public BggWriteHttpClient(
		HttpClient http,
		BggSession session,
		IOptions<BggSettings> settings,
		TimeProvider timeProvider,
		ILogger<BggWriteHttpClient> logger)
	{
		_http = http;
		_session = session;
		_settings = settings.Value;
		_timeProvider = timeProvider;
		_logger = logger;
	}

	[GeneratedRegex("just a moment|security verification|cf-chl", RegexOptions.IgnoreCase)]
	private static partial Regex ChallengePattern();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Whitespace();

	public async Task<long> AddToCollectionAsync(int bggId, string name, CancellationToken cancellationToken = default)
	{
		// Checked before any request, so a missing token cannot leave an item on BGG with no collection item id
		EnsureBearerToken();

		var cookie = await WriteWithSessionAsync(
			AddStep,
			cookie => BuildAddRequest(bggId, name, cookie),
			"Item saved",
			cancellationToken);

		return await LookUpCollectionItemIdAsync(bggId, cookie, true, cancellationToken)
			?? throw new BggWriteException(
				LookupStep,
				$"BGG {LookupStep} found no collection item id for bggId {bggId} after add.");
	}

	public async Task<long?> FindCollectionItemIdAsync(int bggId, CancellationToken cancellationToken = default)
	{
		EnsureBearerToken();
		return await LookUpCollectionItemIdAsync(bggId, null, false, cancellationToken);
	}

	public async Task RemoveFromCollectionAsync(long collId, CancellationToken cancellationToken = default)
	{
		await WriteWithSessionAsync(
			RemoveStep,
			cookie => BuildRemoveRequest(collId, cookie),
			"Item removed from collection",
			cancellationToken);
	}

	public async Task SetRatingAsync(long collId, decimal? rating, CancellationToken cancellationToken = default)
	{
		if (rating is { } value && (value < 1 || value > 10 || value * 2 != decimal.Truncate(value * 2)))
		{
			throw new ArgumentOutOfRangeException(nameof(rating), "A rating must be from 1 to 10 in steps of 0.5.");
		}

		var item = ParseItem(await ReadItemAsync(collId, cancellationToken));
		item["item"]!["rating"] = JsonValue.Create(rating ?? 0m);
		var body = item.ToJsonString();

		await WriteWithSessionAsync(
			RatingStep,
			cookie => BuildSetRatingRequest(collId, body, cookie),
			"Item updated",
			cancellationToken);
	}

	public async Task SetWeightVoteAsync(int bggId, int? weightVote, CancellationToken cancellationToken = default)
	{
		long? column = null;
		if (weightVote is { } level)
		{
			column = BggOwnerPollIds.WeightLevelColumns.TryGetValue(level, out var found)
				? found
				: throw new ArgumentOutOfRangeException(nameof(weightVote), "A weight vote must be from 1 to 5.");
		}

		var pollId = await FindPollIdAsync(WeightVoteStep, BggOwnerPollIds.WeightPoll, bggId, cancellationToken);
		if (column is { } columnId)
		{
			await SendVoteAsync(
				WeightVoteStep,
				BggApiEndpoints.PollAnswer,
				AnswerBody(pollId, BggOwnerPollIds.WeightQuestion, BggOwnerPollIds.WeightRow, columnId),
				cancellationToken);
		}
		else
		{
			await SendVoteAsync(WeightVoteStep, BggApiEndpoints.PollClear, ClearBody(pollId), cancellationToken);
		}
	}

	public async Task SetAgeVoteAsync(int bggId, int ageVote, int? keepMaximumAge, CancellationToken cancellationToken = default)
	{
		var minimumColumn = BggOwnerPollIds.MinimumAgeLevelColumns.TryGetValue(ageVote, out var found)
			? found
			: throw new ArgumentOutOfRangeException(nameof(ageVote), "An age vote must be one of the BGG ages.");
		var maximumColumn = MaximumAgeColumn(keepMaximumAge);

		var pollId = await FindPollIdAsync(AgeVoteStep, BggOwnerPollIds.AgePoll, bggId, cancellationToken);
		await SendVoteAsync(
			AgeVoteStep,
			BggApiEndpoints.PollAnswer,
			AnswerBody(pollId, BggOwnerPollIds.MinimumAgeQuestion, BggOwnerPollIds.MinimumAgeRow, minimumColumn),
			cancellationToken);
		await AnswerMaximumAgeAsync(pollId, maximumColumn, cancellationToken);
	}

	public async Task ClearAgeVoteAsync(int bggId, int? keepMaximumAge, CancellationToken cancellationToken = default)
	{
		var maximumColumn = MaximumAgeColumn(keepMaximumAge);

		var pollId = await FindPollIdAsync(AgeVoteStep, BggOwnerPollIds.AgePoll, bggId, cancellationToken);
		await SendVoteAsync(AgeVoteStep, BggApiEndpoints.PollClear, ClearBody(pollId), cancellationToken);
		await AnswerMaximumAgeAsync(pollId, maximumColumn, cancellationToken);
	}

	public Task<int?> ReadMaximumAgeAsync(int bggId, CancellationToken cancellationToken = default) =>
		ReadPollAsync(bggId, BggOwnerPollIds.AgePoll, BggOwnerValuesParser.ParseMaximumAge, cancellationToken);

	public Task<(int? Minimum, int? Maximum)> ReadAgeVotesAsync(int bggId, CancellationToken cancellationToken = default) =>
		ReadPollAsync(
			bggId,
			BggOwnerPollIds.AgePoll,
			results => (BggOwnerValuesParser.ParseAgeVote(results), BggOwnerValuesParser.ParseMaximumAge(results)),
			cancellationToken);

	private static long? MaximumAgeColumn(int? keepMaximumAge) =>
		keepMaximumAge is { } age
			? BggOwnerPollIds.MaximumAgeLevelColumns.TryGetValue(age, out var column)
				? column
				: throw new ArgumentOutOfRangeException(nameof(keepMaximumAge), "A maximum age must be one of the BGG ages.")
			: null;

	private async Task AnswerMaximumAgeAsync(string pollId, long? maximumColumn, CancellationToken cancellationToken)
	{
		if (maximumColumn is { } column)
		{
			await SendVoteAsync(
				AgeVoteStep,
				BggApiEndpoints.PollAnswer,
				AnswerBody(pollId, BggOwnerPollIds.MaximumAgeQuestion, BggOwnerPollIds.MaximumAgeRow, column),
				cancellationToken);
		}
	}

	private static Dictionary<string, string> AnswerBody(string pollId, long question, long row, long column) =>
		new()
		{
			["pollid"] = pollId,
			["action"] = "answer",
			[$"q{question}r{row}"] = $"c{column}r{row}",
		};

	private static Dictionary<string, string> ClearBody(string pollId) =>
		new() { ["pollid"] = pollId, ["action"] = "clear" };

	private async Task SendVoteAsync(string step, string endpoint, Dictionary<string, string> body, CancellationToken cancellationToken)
	{
		var (result, cookie) = await SendSignedInAsync(
			step,
			cookie => BuildVoteRequest(endpoint, body, cookie),
			response => response.Status == HttpStatusCode.OK && !HasPoll(response.Body),
			cancellationToken);

		if (result.Status != HttpStatusCode.OK || !HasPoll(result.Body))
		{
			throw new BggWriteException(
				step,
				$"BGG {step} was not stored. Status {(int)result.Status}: {Describe(result.Body, cookie)}");
		}
	}

	public Task<int?> ReadWeightVoteAsync(int bggId, CancellationToken cancellationToken = default) =>
		ReadPollAsync(bggId, BggOwnerPollIds.WeightPoll, BggOwnerValuesParser.ParseWeightVote, cancellationToken);

	private async Task<string> FindPollIdAsync(string step, string pollType, int bggId, CancellationToken cancellationToken)
	{
		var url = string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.ItemPoll, pollType, bggId);
		var (result, cookie) = await SendSignedInAsync(
			step,
			cookie => BuildGetRequest(url, cookie),
			response => response.Status == HttpStatusCode.OK && !HasPoll(response.Body),
			cancellationToken);

		if (result.Status != HttpStatusCode.OK)
		{
			throw new BggWriteException(
				step,
				$"BGG {step} poll lookup failed with status {(int)result.Status}: {Describe(result.Body, cookie)}");
		}

		try
		{
			return BggOwnerValuesParser.ParsePollId(result.Body);
		}
		catch (BggOwnerValuesSignedOutException ex)
		{
			throw new BggWriteException(step, $"BGG {step} poll lookup stayed signed out: {ex.Message}");
		}
	}

	private async Task<(StepResult Result, string Cookie)> SendSignedInAsync(
		string step,
		Func<string, HttpRequestMessage> buildRequest,
		Func<StepResult, bool> isSignedOut,
		CancellationToken cancellationToken)
	{
		var cookie = await _session.GetAsync(null, LoginAsync, cancellationToken);
		var result = await SendAsync(step, buildRequest(cookie), cancellationToken);

		if (IsRejectedSession(result.Status) || isSignedOut(result))
		{
			cookie = await _session.GetAsync(cookie, LoginAsync, cancellationToken);
			result = await SendAsync(step, buildRequest(cookie), cancellationToken);
		}

		return (result, cookie);
	}

	private static bool HasPoll(string body)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			return document.RootElement.ValueKind == JsonValueKind.Object
				&& document.RootElement.TryGetProperty("poll", out var poll)
				&& poll.ValueKind == JsonValueKind.Object;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	private HttpRequestMessage BuildVoteRequest(string endpoint, Dictionary<string, string> body, string cookie)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent(body) };
		AddWriteHeaders(request, cookie);
		if (_http.BaseAddress is { } baseAddress)
		{
			request.Headers.TryAddWithoutValidation("Origin", baseAddress.GetLeftPart(UriPartial.Authority));
		}

		return request;
	}

	public async Task<decimal?> ReadRatingAsync(long collId, CancellationToken cancellationToken = default) =>
		BggOwnerValuesParser.ParseRating(await ReadItemAsync(collId, cancellationToken));

	private async Task<string> ReadItemAsync(long collId, CancellationToken cancellationToken)
	{
		var url = string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.CollectionItemById, collId);
		var cookie = await _session.GetAsync(null, LoginAsync, cancellationToken);
		var result = await SendAsync(RatingStep, BuildGetRequest(url, cookie), cancellationToken);

		if (IsRejectedSession(result.Status))
		{
			cookie = await _session.GetAsync(cookie, LoginAsync, cancellationToken);
			result = await SendAsync(RatingStep, BuildGetRequest(url, cookie), cancellationToken);
		}

		return result.Status == HttpStatusCode.OK
			? result.Body
			: throw new BggWriteException(
				RatingStep,
				$"BGG {RatingStep} read failed with status {(int)result.Status}: {Describe(result.Body, cookie)}");
	}

	private static JsonNode ParseItem(string body)
	{
		try
		{
			if (JsonNode.Parse(body) is JsonObject root && root["item"] is JsonObject)
			{
				return root;
			}
		}
		catch (JsonException)
		{
			// The answer is not JSON, which is reported the same way as an answer with no item
		}

		throw new BggWriteException(RatingStep, $"BGG {RatingStep} read returned no collection item.");
	}

	private async Task<string> WriteWithSessionAsync(
		string step,
		Func<string, HttpRequestMessage> buildRequest,
		string expectedMessage,
		CancellationToken cancellationToken)
	{
		var cookie = await _session.GetAsync(null, LoginAsync, cancellationToken);
		var result = await SendAsync(step, buildRequest(cookie), cancellationToken);

		if (IsRejectedSession(result.Status))
		{
			cookie = await _session.GetAsync(cookie, LoginAsync, cancellationToken);
			result = await SendAsync(step, buildRequest(cookie), cancellationToken);
		}

		return result.Status != HttpStatusCode.OK || ParseMessage(result.Body) != expectedMessage
			? throw new BggWriteException(
				step,
				$"BGG {step} failed with status {(int)result.Status}: {Describe(result.Body, cookie)}")
			: cookie;
	}

	public async Task<BggOwnerValues> ReadOwnerValuesAsync(int bggId, long collId, CancellationToken cancellationToken = default)
	{
		var rating = BggOwnerValuesParser.ParseRating(await ReadWithSessionAsync(
			cookie => BuildGetRequest(string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.CollectionItemById, collId), cookie),
			cancellationToken));
		var weightVote = await ReadPollAsync(bggId, BggOwnerPollIds.WeightPoll, BggOwnerValuesParser.ParseWeightVote, cancellationToken);
		var ageVote = await ReadPollAsync(bggId, BggOwnerPollIds.AgePoll, BggOwnerValuesParser.ParseAgeVote, cancellationToken);
		var bestPlayerCounts = await ReadPollAsync(bggId, BggOwnerPollIds.PlayerCountPoll, BggOwnerValuesParser.ParseBestPlayerCounts, cancellationToken);
		return new BggOwnerValues(rating, weightVote, bestPlayerCounts, ageVote);
	}

	private async Task<T> ReadPollAsync<T>(int bggId, string pollType, Func<string, T> parseResults, CancellationToken cancellationToken)
	{
		try
		{
			return await ReadPollOnceAsync(bggId, pollType, parseResults, cancellationToken);
		}
		catch (BggOwnerValuesSignedOutException)
		{
			// A signed-out answer may come from a session that BGG ended, so one new login and one repeat settle it
			await _session.GetAsync(await _session.GetAsync(null, LoginAsync, cancellationToken), LoginAsync, cancellationToken);
			return await ReadPollOnceAsync(bggId, pollType, parseResults, cancellationToken);
		}
	}

	private async Task<T> ReadPollOnceAsync<T>(int bggId, string pollType, Func<string, T> parseResults, CancellationToken cancellationToken)
	{
		var view = await ReadWithSessionAsync(
			cookie => BuildGetRequest(string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.ItemPoll, pollType, bggId), cookie),
			cancellationToken);
		var pollId = BggOwnerValuesParser.ParsePollId(view);
		var results = await ReadWithSessionAsync(
			cookie => BuildGetRequest(string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.PollResults, Uri.EscapeDataString(pollId)), cookie),
			cancellationToken);
		return parseResults(results);
	}

	private async Task<string> ReadWithSessionAsync(Func<string, HttpRequestMessage> buildRequest, CancellationToken cancellationToken)
	{
		var cookie = await _session.GetAsync(null, LoginAsync, cancellationToken);
		var result = await SendAsync(BggOwnerValuesReadException.ReadStep, buildRequest(cookie), cancellationToken);

		if (IsRejectedSession(result.Status))
		{
			cookie = await _session.GetAsync(cookie, LoginAsync, cancellationToken);
			result = await SendAsync(BggOwnerValuesReadException.ReadStep, buildRequest(cookie), cancellationToken);
		}

		return result.Status switch
		{
			HttpStatusCode.OK => result.Body,
			HttpStatusCode.NotFound => throw new BggOwnerValuesReadException(
				$"BGG owner values read found nothing: {Describe(result.Body, cookie)}"),
			_ => throw new BggWriteException(
				BggOwnerValuesReadException.ReadStep,
				$"BGG owner values read failed with status {(int)result.Status}: {Describe(result.Body, cookie)}"),
		};
	}

	private async Task<string> LoginAsync(CancellationToken cancellationToken)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, BggApiEndpoints.Login)
		{
			Content = JsonContent(new
			{
				credentials = new { username = _settings.Username, password = _settings.Password },
			}),
		};
		request.Headers.TryAddWithoutValidation("Accept", "application/json");

		var result = await SendAsync(LoginStep, request, cancellationToken);

		if (result.Status != HttpStatusCode.NoContent)
		{
			throw new BggWriteException(
				LoginStep,
				$"BGG login failed with status {(int)result.Status}: {Describe(result.Body, null)}");
		}

		var cookies = new List<KeyValuePair<string, string>>();
		foreach (var setCookie in result.SetCookies)
		{
			var pair = setCookie.Split(';')[0];
			var separator = pair.IndexOf('=');
			if (separator > 0)
			{
				SetCookie(cookies, pair[..separator], pair[(separator + 1)..]);
			}
		}

		if (cookies.Count == 0)
		{
			throw new BggWriteException(LoginStep, "BGG login returned no session cookies.");
		}

		SetCookie(cookies, "bggusername", _settings.Username);

		return string.Join("; ", cookies.Select(c => $"{c.Key}={c.Value}"));
	}

	private static void SetCookie(List<KeyValuePair<string, string>> cookies, string name, string value)
	{
		var entry = new KeyValuePair<string, string>(name, value);
		var index = cookies.FindIndex(c => c.Key == name);
		if (index >= 0)
		{
			cookies[index] = entry;
		}
		else
		{
			cookies.Add(entry);
		}
	}

	private void EnsureBearerToken()
	{
		if (string.IsNullOrWhiteSpace(_settings.BearerToken))
		{
			throw new BggWriteException(LookupStep, "BGG collection item id lookup needs a bearer token.");
		}
	}

	private async Task<long?> LookUpCollectionItemIdAsync(int bggId, string? cookie, bool retryWhenAbsent, CancellationToken cancellationToken)
	{
		var url = string.Format(
			CultureInfo.InvariantCulture,
			BggApiEndpoints.CollectionItemLookup,
			Uri.EscapeDataString(_settings.Username),
			bggId);

		var answered = false;
		for (var attempt = 1; attempt <= LookupAttempts; attempt++)
		{
			if (attempt > 1)
			{
				await Task.Delay(TimeSpan.FromSeconds(attempt * 2), _timeProvider, cancellationToken);
			}

			var request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.BearerToken.Trim());

			var result = await SendAsync(LookupStep, request, cancellationToken);

			if (result.Status == HttpStatusCode.Accepted)
			{
				continue;
			}

			if (result.Status != HttpStatusCode.OK)
			{
				throw new BggWriteException(
					LookupStep,
					$"BGG {LookupStep} failed with status {(int)result.Status}: {Describe(result.Body, cookie)}");
			}

			answered = true;
			var collId = FindCollectionItemId(result.Body, bggId);
			if (collId is not null)
			{
				return collId.Value;
			}

			if (!retryWhenAbsent)
			{
				return null;
			}
		}

		return answered || retryWhenAbsent
			? null
			: throw new BggWriteException(LookupStep, $"BGG {LookupStep} was not ready for bggId {bggId}.");
	}

	private async Task<StepResult> SendAsync(string step, HttpRequestMessage request, CancellationToken cancellationToken)
	{
		HttpResponseMessage response;
		try
		{
			response = await _http.SendAsync(request, cancellationToken);
		}
		catch (HttpRequestException ex)
		{
			throw new BggWriteUnavailableException(step, $"BGG {step} request failed.", ex);
		}
		catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
		{
			throw new BggWriteUnavailableException(step, $"BGG {step} request failed. {ex.Message}", ex);
		}

		using (response)
		{
			var body = await response.Content.ReadAsStringAsync(cancellationToken);
			var setCookies = response.Headers.TryGetValues("Set-Cookie", out var values)
				? values.ToList()
				: [];

			_logger.LogInformation(
				"BGG {Step}: {Method} {Path} -> {Status}",
				step,
				request.Method,
				PathOf(request),
				(int)response.StatusCode);

			// Runs before any status check, so a challenge page on a 403 is not read as a rejected session
			return ChallengePattern().IsMatch(body)
				? throw new BggWriteException(step, $"BGG Cloudflare challenge during {step}.")
				: IsUnavailableStatus(response.StatusCode)
				? throw new BggWriteUnavailableException(step, $"BGG {step} failed with status {(int)response.StatusCode}: {Describe(body, CookieOf(request))}")
				: new StepResult(response.StatusCode, body, setCookies);
		}
	}

	private static string? CookieOf(HttpRequestMessage request) =>
		request.Headers.TryGetValues("Cookie", out var values) ? string.Join("; ", values) : null;

	private static bool IsUnavailableStatus(HttpStatusCode status) =>
		status is HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

	private static HttpRequestMessage BuildAddRequest(int bggId, string name, string cookie)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, BggApiEndpoints.CollectionItem)
		{
			Content = JsonContent(new
			{
				item = new
				{
					collid = 0,
					pp_currency = "USD",
					cv_currency = "USD",
					objecttype = "thing",
					objectid = bggId.ToString(CultureInfo.InvariantCulture),
					status = new { own = true },
					objectname = name,
					acquisitiondate = (string?)null,
					invdate = (string?)null,
				},
			}),
		};
		AddWriteHeaders(request, cookie);
		return request;
	}

	private static HttpRequestMessage BuildRemoveRequest(long collId, string cookie)
	{
		var request = new HttpRequestMessage(
			HttpMethod.Delete,
			string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.CollectionItemById, collId));
		AddWriteHeaders(request, cookie);
		return request;
	}

	private static HttpRequestMessage BuildSetRatingRequest(long collId, string body, string cookie)
	{
		var request = new HttpRequestMessage(
			HttpMethod.Put,
			string.Format(CultureInfo.InvariantCulture, BggApiEndpoints.CollectionItemById, collId))
		{
			Content = JsonText(body),
		};
		AddWriteHeaders(request, cookie);
		return request;
	}

	private static HttpRequestMessage BuildGetRequest(string url, string cookie)
	{
		var request = new HttpRequestMessage(HttpMethod.Get, url);
		AddWriteHeaders(request, cookie);
		return request;
	}

	private static void AddWriteHeaders(HttpRequestMessage request, string cookie)
	{
		request.Headers.TryAddWithoutValidation("Accept", "application/json");
		request.Headers.TryAddWithoutValidation("X-KL-Ajax-Request", "Ajax_Request");
		request.Headers.TryAddWithoutValidation("Cookie", cookie);
	}

	private static StringContent JsonContent(object body) => JsonText(JsonSerializer.Serialize(body));

	private static StringContent JsonText(string json)
	{
		var content = new StringContent(json, Encoding.UTF8);
		content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		return content;
	}

	private static bool IsRejectedSession(HttpStatusCode status) =>
		status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

	private static string PathOf(HttpRequestMessage request)
	{
		var path = (request.RequestUri?.OriginalString ?? string.Empty).Split('?')[0];
		return path.StartsWith('/') ? path : "/" + path;
	}

	private static string? ParseMessage(string body)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			return TextOf(document.RootElement, "message");
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static long? FindCollectionItemId(string body, int bggId)
	{
		try
		{
			var expected = bggId.ToString(CultureInfo.InvariantCulture);
			var item = XDocument.Parse(body).Descendants("item")
				.FirstOrDefault(e => (string?)e.Attribute("objectid") == expected);
			return long.TryParse((string?)item?.Attribute("collid"), CultureInfo.InvariantCulture, out var collId) && collId > 0
				? collId
				: null;
		}
		catch (XmlException)
		{
			return null;
		}
	}

	private string Describe(string body, string? cookie) => Redact(Summarise(Redact(body, cookie)), cookie);

	private static string Summarise(string body)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			var root = document.RootElement;
			var message = TextOf(root, "message") ?? NestedMessage(root) ?? TextOf(root, "error");
			if (!string.IsNullOrEmpty(message))
			{
				return message;
			}
		}
		catch (JsonException)
		{
			// Not JSON, so the raw text is the summary
		}

		var trimmed = Whitespace().Replace(body, " ").Trim();
		return trimmed.Length == 0 ? "(empty body)" : trimmed[..Math.Min(SummaryLength, trimmed.Length)];
	}

	private static string? NestedMessage(JsonElement root) =>
		root.ValueKind == JsonValueKind.Object
			&& root.TryGetProperty("errors", out var errors)
				? TextOf(errors, "message")
				: null;

	private static string? TextOf(JsonElement element, string property)
	{
		return element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)
			? null
			: value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
	}

	private string Redact(string text, string? cookie)
	{
		var secrets = new List<string>();
		secrets.AddRange(WithTrimmed(_settings.Password));
		secrets.AddRange(WithTrimmed(_settings.BearerToken));

		if (cookie is not null)
		{
			foreach (var pair in cookie.Split("; "))
			{
				var separator = pair.IndexOf('=');
				if (separator > 0 && separator < pair.Length - 1 && pair[..separator] != "bggusername")
				{
					secrets.Add(pair[(separator + 1)..]);
				}
			}
		}

		// BGG usernames are not case-sensitive, so an echoed username can differ in case
		var masked = secrets.Select(value => (Value: value, Comparison: StringComparison.Ordinal))
			.Concat(WithTrimmed(_settings.Username).Select(value => (Value: value, Comparison: StringComparison.OrdinalIgnoreCase)));

		// Longest first, so a value that holds a shorter one is masked whole
		foreach (var (value, comparison) in masked.OrderByDescending(m => m.Value.Length))
		{
			text = text.Replace(value, Redacted, comparison);
		}

		return text;
	}

	private static IEnumerable<string> WithTrimmed(string value) =>
		new[] { value, value.Trim() }.Where(form => form.Length > 0);

	private sealed record StepResult(HttpStatusCode Status, string Body, IReadOnlyList<string> SetCookies);
}