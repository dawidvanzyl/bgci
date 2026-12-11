using BggIntegration.Application.Exceptions;
using BggIntegration.Application.Queries;
using BggIntegration.Domain.Models;
using BggIntegration.Testing;
using BggIntegration.Testing.Factories;
using GameCollection.Application.Queries;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace BggIntegration.Application.Tests.Queries;

public sealed class SearchBggQueryHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private readonly BggIntegrationTestContext _context;
	private readonly SearchBggQueryHandler _handler;

	public SearchBggQueryHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasLocalGames();
		_handler = _context.ServiceProvider.GetRequiredService<SearchBggQueryHandler>();
	}

	[Fact]
	[Trait("AC", "181UC10")]
	public async Task Handle_Query_ReturnsClientResults()
	{
		var expected = BggSearchResultFactory.Create();
		_context.Clients.BggClientMock
			.Setup(c => c.SearchAsync("catan", It.IsAny<CancellationToken>()))
			.ReturnsAsync([expected]);
		SetUpDetails(BggGameDetailsFactory.Create(bggId: expected.BggId));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.ShouldBe([expected]);
	}

	[Theory]
	[Trait("AC", "181UC10")]
	[InlineData("")]
	[InlineData("   ")]
	public async Task Handle_BlankQuery_ReturnsEmptyWithoutCallingBgg(string query)
	{
		var results = await _handler.Handle(new SearchBggQuery(query), CancellationToken.None);

		results.ShouldBeEmpty();
		_context.Clients.BggClientMock
			.Verify(c => c.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "181UC1")]
	public async Task Handle_DetailsHoldImages_AddsThumbnailOrElseImage()
	{
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13), BggSearchResultFactory.Create(bggId: 14, name: "Azul"));
		SetUpDetails(
			BggGameDetailsFactory.Create(bggId: 13, thumbnailUrl: "thumb-13", imageUrl: "image-13"),
			BggGameDetailsFactory.Create(bggId: 14, imageUrl: "image-14"));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.Select(r => r.ThumbnailUrl).ShouldBe(["thumb-13", "image-14"]);
	}

	[Fact]
	[Trait("AC", "181UC2")]
	public async Task Handle_ExpansionWithBaseGameOnShelf_ReturnsItMarkedAsExpansion()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 13));
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13), BggSearchResultFactory.Create(bggId: 325, name: "Catan: Seafarers"));
		SetUpDetails(BggGameDetailsFactory.Create(bggId: 13), Expansion(325, 13));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.Select(r => (r.BggId, r.IsExpansion)).ShouldBe([(13, false), (325, true)]);
	}

	[Fact]
	[Trait("AC", "181UC2")]
	public async Task Handle_ExpansionWithoutBaseGameOnShelf_LeavesItOut()
	{
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13), BggSearchResultFactory.Create(bggId: 325, name: "Catan: Seafarers"));
		SetUpDetails(BggGameDetailsFactory.Create(bggId: 13), Expansion(325, 13));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.Select(r => r.BggId).ShouldBe([13]);
	}

	[Fact]
	[Trait("AC", "181UC2")]
	public async Task Handle_BaseGameOnShelfOnlyAsAnExpansion_LeavesTheExpansionOut()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 13, parentGameId: Guid.NewGuid()));
		SetUpSearch(BggSearchResultFactory.Create(bggId: 325, name: "Catan: Seafarers"));
		SetUpDetails(Expansion(325, 13));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "181UC3")]
	public async Task Handle_ResultLeftOutOfTheDetails_LeavesItOut()
	{
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13), BggSearchResultFactory.Create(bggId: 14, name: "Azul"));
		SetUpDetails(BggGameDetailsFactory.Create(bggId: 13));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		results.Select(r => r.BggId).ShouldBe([13]);
	}

	[Fact]
	[Trait("AC", "181UC5")]
	public async Task Handle_ManyResults_ReadsTheFirstHundredInCallsOfTwenty()
	{
		SetUpSearch(Enumerable.Range(1, 130).Select(id => BggSearchResultFactory.Create(bggId: id)).ToArray());
		var asked = new List<int[]>();
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.Callback<IReadOnlyCollection<int>, CancellationToken>((ids, _) => asked.Add([.. ids]))
			.ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
				ids.ToDictionary(id => id, id => BggGameDetailsFactory.Create(bggId: id)));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		asked.Select(ids => ids.Length).ShouldBe([20, 20, 20, 20, 20]);
		asked.SelectMany(ids => ids).ShouldBe(Enumerable.Range(1, 100));
		results.Count.ShouldBe(100);
	}

	[Fact]
	[Trait("AC", "181UC4")]
	public async Task Handle_DetailsCallFails_FailsTheSearch()
	{
		SetUpSearch(BggSearchResultFactory.Create());
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggUnavailableException("BGG answered with status 503.", new HttpRequestException()));

		await Should.ThrowAsync<BggUnavailableException>(() => _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "181UC5")]
	public async Task Handle_NoResults_ReadsNoDetailsAndNoShelf()
	{
		SetUpSearch();

		var results = await _handler.Handle(new SearchBggQuery("zzz"), CancellationToken.None);

		results.ShouldBeEmpty();
		_context.Clients.BggClientMock.Verify(
			c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "181UC6")]
	public async Task Handle_SecondSearch_ReadsOnlyTheResultsNotReadBefore()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 13));
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13), BggSearchResultFactory.Create(bggId: 325, name: "Catan: Seafarers"));
		SetUpDetails(BggGameDetailsFactory.Create(bggId: 13, thumbnailUrl: "thumb-13"), Expansion(325, 13));
		await _handler.Handle(new SearchBggQuery("cata"), CancellationToken.None);
		SetUpSearch(
			BggSearchResultFactory.Create(bggId: 13),
			BggSearchResultFactory.Create(bggId: 325, name: "Catan: Seafarers"),
			BggSearchResultFactory.Create(bggId: 14, name: "Catan Junior"));
		var asked = CaptureDetailCalls(BggGameDetailsFactory.Create(bggId: 14));

		var results = await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		asked.ShouldBe([[14]]);
		results.Select(r => (r.BggId, r.ThumbnailUrl, r.IsExpansion)).ShouldBe([(13, "thumb-13", false), (325, null, true), (14, null, false)]);
	}

	[Fact]
	[Trait("AC", "181UC6")]
	public async Task Handle_CachedDetailsOlderThanADay_ReadsThemAgain()
	{
		SetUpSearch(BggSearchResultFactory.Create(bggId: 13));
		SetUpDetails(BggGameDetailsFactory.Create(bggId: 13));
		await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);
		_context.Time.Advance(TimeSpan.FromDays(1) + TimeSpan.FromSeconds(1));
		var asked = CaptureDetailCalls(BggGameDetailsFactory.Create(bggId: 13));

		await _handler.Handle(new SearchBggQuery("catan"), CancellationToken.None);

		asked.ShouldBe([[13]]);
	}

	private List<int[]> CaptureDetailCalls(params BggGameDetails[] details)
	{
		var asked = new List<int[]>();
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.Callback<IReadOnlyCollection<int>, CancellationToken>((ids, _) => asked.Add([.. ids]))
			.ReturnsAsync(details.ToDictionary(d => d.BggId));
		return asked;
	}

	private static BggGameDetails Expansion(int bggId, int baseBggId) =>
		BggGameDetailsFactory.Create(bggId: bggId) with { ParentBggIds = [baseBggId] };

	private void SetUpSearch(params BggSearchResult[] found)
	{
		_context.Clients.BggClientMock
			.Setup(c => c.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(found);
	}

	private void SetUpDetails(params BggGameDetails[] details)
	{
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(details.ToDictionary(d => d.BggId));
	}
}