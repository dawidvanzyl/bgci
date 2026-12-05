using Api.Hosting;
using BggIntegration.Application.Queries;
using BggIntegration.Infrastructure;
using GameCollection.Application;
using GameCollection.Infrastructure;
using GameCollection.Infrastructure.Postgres;
using Jobs.Infrastructure;
using Jobs.Infrastructure.Postgres;
using Shared.Persistence.Migrations;
using System.Text.Json;
using System.Text.Json.Serialization;

PostgresClientSettings.Apply();

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers()
	.AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// MediatR — register handlers from all application assemblies
builder.Services.AddMediatR(cfg =>
{
	cfg.RegisterServicesFromAssembly(typeof(CollectedGameMappings).Assembly);
	cfg.RegisterServicesFromAssembly(typeof(SearchBggQueryHandler).Assembly);
});

// Infrastructure (the BGG availability probe is registered inside AddBggIntegrationInfrastructure)
builder.Services.AddGameCollectionInfrastructure(builder.Configuration);
builder.Services.AddBggIntegrationInfrastructure(builder.Configuration);
builder.Services.AddJobsInfrastructure(builder.Configuration, installHangfireSchema: false);

// CORS — allow a frontend on another origin, as when config.js sets API_OVERRIDE
builder.Services.AddCors(options =>
{
	options.AddDefaultPolicy(policy =>
		policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Run DB migrations at startup
await app.Services.GetRequiredService<DatabaseMigrationRunner>().RunAsync(app.Lifetime.ApplicationStopping);
await app.Services.GetRequiredService<JobsDatabaseMigrator>().RunAsync(app.Lifetime.ApplicationStopping);
var schemaWait = TimeSpan.FromSeconds(app.Configuration.GetValue("Jobs:HangfireSchemaWaitSeconds", 60));
if (!await app.Services.GetRequiredService<JobsDatabaseMigrator>().WaitForHangfireSchemaAsync(schemaWait, app.Lifetime.ApplicationStopping))
	app.Logger.LogWarning("The Hangfire schema does not exist yet. Queued BGG writes fail until the jobs service has installed it.");

app.UseFrontend();
app.UseCors();
app.MapControllers();

app.Run();

public partial class Program;