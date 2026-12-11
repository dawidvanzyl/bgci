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

public sealed class GetBggAddPreviewQueryHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private readonly BggIntegrationTestContext _context;
	private readonly GetBggAddPreviewQueryHandler _handler;

	public GetBggAddPreviewQueryHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasLocalGames();
		_handler = _context.ServiceProvider.GetRequiredService<GetBggAddPreviewQueryHandler>();
	}

	[Fact]
	[Trait("AC", "181UC7")]
	public async Task Handle_UnknownGame_ReturnsNull()
	{
		var command = await _handler.Handle(new GetBggAddPreviewQuery(13), CancellationToken.None);

		command.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "181UC7")]
	public async Task Handle_BaseGame_ReturnsCommandWithoutParentAndReadsNoShelf()
	{
		HasDetails(BggGameDetailsFactory.Create(bggId: 13));

		var command = await _handler.Handle(new GetBggAddPreviewQuery(13), CancellationToken.None);

		command.ShouldNotBeNull();
		command.BggId.ShouldBe(13);
		command.ParentGameId.ShouldBeNull();
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "181UC7")]
	public async Task Handle_ExpansionWithBaseGameOnShelf_LinksTheFirstBaseGameOnShelf()
	{
		var second = CollectedGameDtoFactory.Create(bggId: 300);
		var third = CollectedGameDtoFactory.Create(bggId: 400);
		_context.Services.HasLocalGames(third, second);
		HasDetails(BggGameDetailsFactory.Create(bggId: 301) with { ParentBggIds = [200, 300, 400] });

		var command = await _handler.Handle(new GetBggAddPreviewQuery(301), CancellationToken.None);

		command.ShouldNotBeNull();
		command.ParentGameId.ShouldBe(second.Id);
	}

	[Fact]
	[Trait("AC", "181UC7")]
	public async Task Handle_ExpansionWithoutBaseGameOnShelf_ReturnsCommandWithoutParent()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 999));
		HasDetails(BggGameDetailsFactory.Create(bggId: 301) with { ParentBggIds = [300] });

		var command = await _handler.Handle(new GetBggAddPreviewQuery(301), CancellationToken.None);

		command.ShouldNotBeNull();
		command.ParentGameId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "181UC7")]
	public async Task Handle_ParentIdHeldOnlyByAnExpansionOnShelf_DoesNotLinkToThatExpansion()
	{
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 300, parentGameId: Guid.NewGuid()));
		HasDetails(BggGameDetailsFactory.Create(bggId: 301) with { ParentBggIds = [300] });

		var command = await _handler.Handle(new GetBggAddPreviewQuery(301), CancellationToken.None);

		command.ShouldNotBeNull();
		command.ParentGameId.ShouldBeNull();
	}

	private void HasDetails(BggGameDetails details)
	{
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsAsync(details.BggId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(details);
	}
}