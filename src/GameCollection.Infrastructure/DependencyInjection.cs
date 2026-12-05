using GameCollection.Domain.Repositories;
using GameCollection.Infrastructure.Postgres;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shared.Persistence.Migrations;

namespace GameCollection.Infrastructure;

public static class DependencyInjection
{
	public static IServiceCollection AddGameCollectionInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = BuildConnectionString(configuration);

		services.AddScoped<ICollectedGameRepository>(
			_ => new PostgresCollectedGameRepository(connectionString));

		services.AddScoped<IMetricSnapshotRepository>(
			_ => new PostgresMetricSnapshotRepository(connectionString));

		services.AddSingleton(new DatabaseMigrationRunner(connectionString, MigrationScripts.LoadEmbedded(typeof(DependencyInjection).Assembly, "GameCollection.Infrastructure.Postgres.Scripts.")));

		return services;
	}

	private static string BuildConnectionString(IConfiguration configuration)
	{
		var port = int.TryParse(Require(configuration, "Database:Port"), out var parsedPort)
			? parsedPort
			: throw new InvalidOperationException("The configuration key 'Database:Port' must be a number.");

		return new NpgsqlConnectionStringBuilder
		{
			Host = Require(configuration, "Database:Host"),
			Port = port,
			Database = Require(configuration, "Database:Name"),
			Username = Require(configuration, "Database:User"),
			Password = Require(configuration, "Database:Password")
		}.ConnectionString;
	}

	private static string Require(IConfiguration configuration, string key)
	{
		var value = configuration[key];
		return string.IsNullOrWhiteSpace(value)
			? throw new InvalidOperationException($"The configuration key '{key}' is missing or empty.")
			: value;
	}
}