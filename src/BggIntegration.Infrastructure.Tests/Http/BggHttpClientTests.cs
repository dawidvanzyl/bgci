using BggIntegration.Application.Exceptions;
using BggIntegration.Infrastructure.Http;
using Shouldly;
using System.Net;
using Xunit;

namespace BggIntegration.Infrastructure.Tests.Http;

public sealed class BggHttpClientTests
{
	[Theory]
	[InlineData(HttpStatusCode.InternalServerError)]
	[InlineData(HttpStatusCode.ServiceUnavailable)]
	[InlineData(HttpStatusCode.TooManyRequests)]
	[Trait("AC", "141UC5")]
	public async Task GetCollectionAsync_TransientStatus_ReportsBggUnavailable(HttpStatusCode status)
	{
		var client = CreateClient(FakeBggHandler.Answer(status));

		var error = await Should.ThrowAsync<BggUnavailableException>(
			() => client.GetCollectionAsync("owner", TestContext.Current.CancellationToken));

		error.Message.ShouldBe($"BGG answered with status {(int)status}.");
	}

	[Fact]
	[Trait("AC", "141UC5")]
	public async Task GetCollectionAsync_NoAnswer_ReportsBggUnavailable()
	{
		var client = CreateClient(() => throw new HttpRequestException("connection refused"));

		await Should.ThrowAsync<BggUnavailableException>(
			() => client.GetCollectionAsync("owner", TestContext.Current.CancellationToken));
	}

	[Fact]
	[Trait("AC", "141UC5")]
	public async Task GetCollectionAsync_Timeout_ReportsBggUnavailable()
	{
		var client = CreateClient(() => throw new TaskCanceledException("timeout"));

		var error = await Should.ThrowAsync<BggUnavailableException>(
			() => client.GetCollectionAsync("owner", TestContext.Current.CancellationToken));

		error.Message.ShouldBe("BGG did not answer in time.");
	}

	[Fact]
	[Trait("AC", "141UC5")]
	public async Task GetCollectionAsync_Unauthorized_IsNotReportedAsUnavailable()
	{
		var client = CreateClient(FakeBggHandler.Answer(HttpStatusCode.Unauthorized));

		await Should.ThrowAsync<HttpRequestException>(
			() => client.GetCollectionAsync("owner", TestContext.Current.CancellationToken));
	}

	private static BggHttpClient CreateClient(Func<HttpResponseMessage> answer)
	{
		var handler = new FakeBggHandler();
		handler.Script("lookup", answer);
		return new BggHttpClient(new HttpClient(handler) { BaseAddress = new Uri("https://boardgamegeek.com/") });
	}
}