using BggIntegration.Application.Commands;
using BggIntegration.Infrastructure;
using GameCollection.Application;
using GameCollection.Infrastructure;
using GameCollection.Infrastructure.Postgres;
using Jobs.Application;
using Jobs.Infrastructure;
using Jobs.Worker;

PostgresClientSettings.Apply();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMediatR(cfg =>
{
	cfg.RegisterServicesFromAssembly(typeof(CollectedGameMappings).Assembly);
	cfg.RegisterServicesFromAssembly(typeof(BggJobPolicy).Assembly);
	cfg.RegisterServicesFromAssembly(typeof(RunBggSyncCommand).Assembly);
});

builder.Services.AddGameCollectionInfrastructure(builder.Configuration);
builder.Services.AddBggIntegrationInfrastructure(builder.Configuration, runAvailabilityProbe: false);
builder.Services.AddJobsInfrastructure(builder.Configuration, installHangfireSchema: true);
builder.Services.AddJobsWorker(builder.Configuration);

var app = builder.Build();

app.UseQaResetControl();
app.UseJobsDashboard();
app.UseBggLiveTestSchedule();
app.UseBggSyncSchedule();
app.UseBggRefreshSchedule();

app.Run();