using BggIntegration.Application.Commands;
using BggIntegration.Application.Models;
using BggIntegration.Application.Queries;
using BggIntegration.Application.Services;
using BggIntegration.Domain.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BggIntegration.Testing;

/// <summary>
/// Builds <see cref="BggIntegrationTestContext"/> instances. Use it as an xUnit class fixture
/// (<c>IClassFixture&lt;BggIntegrationTestFixture&gt;</c>) and call <see cref="CreateContext"/>
/// in the test constructor, so every test gets fresh mocks.
/// Register a new handler here when you add one to BggIntegration.Application. The handler
/// registration test fails until you do.
/// </summary>
public sealed class BggIntegrationTestFixture
{
	public BggIntegrationTestContext CreateContext()
	{
		return new BggIntegrationTestContext(context =>
		{
			var services = new ServiceCollection();

			RegisterLogging(services);
			RegisterClients(services, context);
			RegisterServices(services, context);
			RegisterHandlers(services);

			return services.BuildServiceProvider();
		});
	}

	private static void RegisterLogging(ServiceCollection services)
	{
		services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
	}

	private static void RegisterClients(ServiceCollection services, BggIntegrationTestContext context)
	{
		services.AddTransient(_ => context.Clients.BggClientMock.Object);
	}

	private static void RegisterServices(ServiceCollection services, BggIntegrationTestContext context)
	{
		services.AddTransient(_ => context.Services.MediatorMock.Object);
		services.AddTransient(_ => context.Services.SyncQueueMock.Object);
		services.AddTransient(_ => context.Services.SyncJobStatesMock.Object);
		services.AddTransient(_ => context.Services.SyncRunLogMock.Object);
		services.AddTransient(_ => context.Services.RefreshRunLogMock.Object);
		services.AddTransient(_ => context.Services.RunErrorLogMock.Object);
		services.AddTransient(_ => context.Services.JobScheduleMock.Object);
		services.AddTransient(_ => Options.Create(new BggSettings { Username = context.BggUsername }));
		services.AddTransient(_ => Options.Create(new BggRefreshSettings { BatchDelaySeconds = context.BatchDelaySeconds }));
		services.AddTransient<TimeProvider>(_ => context.Time);
		services.AddSingleton<BggSearchDetailsCache>();
	}

	private static void RegisterHandlers(ServiceCollection services)
	{
		services.AddTransient<GetBggCollectionQueryHandler>();
		services.AddTransient<GetBggSyncStatusQueryHandler>();
		services.AddTransient<GetSyncStatusQueryHandler>();
		services.AddTransient<RequestBggSyncCommandHandler>();
		services.AddTransient<RunBggSyncCommandHandler>();
		services.AddTransient<RunBggRefreshCommandHandler>();
		services.AddTransient<GetBggExpansionsQueryHandler>();
		services.AddTransient<GetBggAddPreviewQueryHandler>();
		services.AddTransient<GetBggGameDetailsQueryHandler>();
		services.AddTransient<SearchBggQueryHandler>();
	}
}