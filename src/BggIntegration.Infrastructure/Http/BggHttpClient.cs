using BggIntegration.Application.Exceptions;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using BggIntegration.Infrastructure.Constants;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using System.Net;
using System.Xml.Linq;

namespace BggIntegration.Infrastructure.Http;

public class BggHttpClient : IBggClient
{
	// BGG answers 400 for more ids in one thing call
	private const int _maxIdsPerThingCall = 20;

	private readonly HttpClient _http;

	// BGG returns HTTP 202 when the request is queued — retry with exponential backoff until 200
	private static readonly ResiliencePipeline<HttpResponseMessage> _bggPollingPipeline =
		new ResiliencePipelineBuilder<HttpResponseMessage>()
			.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
			{
				ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
					.HandleResult(r => r.StatusCode == HttpStatusCode.Accepted),
				MaxRetryAttempts = 5,
				BackoffType = DelayBackoffType.Exponential,
				Delay = TimeSpan.FromSeconds(2),
				UseJitter = false,
				OnRetry = args =>
				{
					args.Outcome.Result?.Dispose();
					return ValueTask.CompletedTask;
				},
			})
			.Build();

	public BggHttpClient(HttpClient http)
	{
		_http = http;
	}

	public async Task<IReadOnlyList<BggSearchResult>> SearchAsync(string query, CancellationToken cancellationToken = default)
	{
		var url = string.Format(BggApiEndpoints.Search, Uri.EscapeDataString(query));
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseSearchResults(xml);
	}

	public async Task<BggGameDetails?> GetGameDetailsAsync(int bggId, CancellationToken cancellationToken = default)
	{
		var url = string.Format(BggApiEndpoints.GameDetail, bggId);
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseGameDetails(xml, bggId);
	}

	public async Task<IReadOnlyDictionary<int, BggGameDetails>> GetGameDetailsBatchAsync(IReadOnlyCollection<int> bggIds, CancellationToken cancellationToken = default)
	{
		ArgumentOutOfRangeException.ThrowIfZero(bggIds.Count, nameof(bggIds));
		ArgumentOutOfRangeException.ThrowIfGreaterThan(bggIds.Count, _maxIdsPerThingCall, nameof(bggIds));
		var url = string.Format(BggApiEndpoints.GameDetail, string.Join(',', bggIds));
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseGameDetailsBatch(xml);
	}

	public async Task<IReadOnlyList<BggCollectionItem>> GetCollectionAsync(string username, CancellationToken cancellationToken = default)
	{
		var url = string.Format(BggApiEndpoints.Collection, Uri.EscapeDataString(username));
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseCollection(xml);
	}

	public async Task<IReadOnlyList<BggCollectionItem>> GetExpansionCollectionAsync(string username, CancellationToken cancellationToken = default)
	{
		var url = string.Format(BggApiEndpoints.ExpansionCollection, Uri.EscapeDataString(username));
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseCollection(xml);
	}

	public async Task<IReadOnlyList<BggSearchResult>> GetExpansionsForGameAsync(int bggId, CancellationToken cancellationToken = default)
	{
		var url = string.Format(BggApiEndpoints.GameDetail, bggId);
		var xml = await FetchXmlAsync(url, cancellationToken);
		return BggXmlParser.ParseExpansionLinks(xml);
	}

	private async Task<XDocument> FetchXmlAsync(string url, CancellationToken cancellationToken)
	{
		using var response = await GetAsync(url, cancellationToken);

		if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
		{
			var message = $"BGG answered with status {(int)response.StatusCode}.";
			throw new BggUnavailableException(message, new HttpRequestException(message, null, response.StatusCode));
		}

		if (response.StatusCode == HttpStatusCode.Accepted)
		{
			throw new InvalidOperationException($"BGG API did not return a result after retries for URL: {url}");
		}

		response.EnsureSuccessStatusCode();
		var content = await response.Content.ReadAsStringAsync(cancellationToken);
		return XDocument.Parse(content);
	}

	private async Task<HttpResponseMessage> GetAsync(string url, CancellationToken cancellationToken)
	{
		try
		{
			return await _bggPollingPipeline.ExecuteAsync(
				async ct => await _http.GetAsync(url, ct),
				cancellationToken);
		}
		catch (HttpRequestException ex)
		{
			throw new BggUnavailableException("No answer from BGG.", ex);
		}
		catch (TimeoutRejectedException ex)
		{
			throw new BggUnavailableException("BGG did not answer in time.", ex);
		}
		catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
		{
			throw new BggUnavailableException("BGG did not answer in time.", ex);
		}
		catch (BrokenCircuitException ex)
		{
			throw new BggUnavailableException("BGG was unavailable.", ex);
		}
	}
}