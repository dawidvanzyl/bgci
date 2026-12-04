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

	[Fact]
	[Trait("AC", "142UC7")]
	public async Task GetGameDetailsBatchAsync_SeveralIds_AsksForThemInOneCallWithStatisticsAndNoType()
	{
		var handler = new FakeBggHandler();
		handler.Script("GET /xmlapi2/thing", FakeBggHandler.Answer(HttpStatusCode.OK, """<items><item id="13"/><item id="325"/></items>"""));

		var details = await CreateClient(handler).GetGameDetailsBatchAsync([13, 325], TestContext.Current.CancellationToken);

		details.Keys.ShouldBe([13, 325]);
		handler.Requests.ShouldHaveSingleItem().Query.ShouldBe("?id=13,325&stats=1");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(21)]
	[Trait("AC", "142UC7")]
	public async Task GetGameDetailsBatchAsync_NoIdOrMoreThanTwenty_ThrowsWithoutACall(int count)
	{
		var handler = new FakeBggHandler();

		await Should.ThrowAsync<ArgumentOutOfRangeException>(
			() => CreateClient(handler).GetGameDetailsBatchAsync(Enumerable.Range(1, count).ToList(), TestContext.Current.CancellationToken));

		handler.Requests.ShouldBeEmpty();
	}

	private static BggHttpClient CreateClient(Func<HttpResponseMessage> answer)
	{
		var handler = new FakeBggHandler();
		handler.Script("lookup", answer);
		return CreateClient(handler);
	}

	private static BggHttpClient CreateClient(FakeBggHandler handler) =>
		new(new HttpClient(handler) { BaseAddress = new Uri("https://boardgamegeek.com/") });
}