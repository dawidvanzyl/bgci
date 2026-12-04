using BggIntegration.Application.Commands;
using BggIntegration.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace BggIntegration.Application.Tests.Commands;

public sealed class RequestBggSyncCommandHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private readonly BggIntegrationTestContext _context;

	public RequestBggSyncCommandHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
	}

	[Fact]
	[Trait("AC", "141UC3")]
	public async Task Handle_ConfiguredUsername_QueuesOneManualSyncAndDoesNotRunIt()
	{
		var result = await RequestAsync();

		result.ShouldBe(RequestBggSyncResult.Queued);
		_context.Services.SyncQueueMock.Verify(q => q.QueueManualSyncAsync(It.IsAny<CancellationToken>()), Times.Once);
		_context.Clients.BggClientMock.Invocations.ShouldBeEmpty();
		_context.Services.MediatorMock.Invocations.ShouldBeEmpty();
	}

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	[Trait("AC", "141UC4")]
	public async Task Handle_NoConfiguredUsername_RefusesAndQueuesNothing(string username)
	{
		_context.BggUsername = username;

		var result = await RequestAsync();

		result.ShouldBe(RequestBggSyncResult.NotConfigured);
		_context.Services.SyncQueueMock.Invocations.ShouldBeEmpty();
	}

	private Task<RequestBggSyncResult> RequestAsync() =>
		_context.ServiceProvider.GetRequiredService<RequestBggSyncCommandHandler>()
			.Handle(new RequestBggSyncCommand(), TestContext.Current.CancellationToken);
}