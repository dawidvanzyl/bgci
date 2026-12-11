using BggIntegration.Application.Models;
using BggIntegration.Application.Services;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using BggIntegration.Infrastructure.Constants;
using BggIntegration.Infrastructure.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Headers;

namespace BggIntegration.Infrastructure;

public static class DependencyInjection
{
	public static IServiceCollection AddBggIntegrationInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration,
		bool runAvailabilityProbe = true)
	{
		services.Configure<BggSettings>(configuration.GetSection("Bgg"));
		services.Configure<BggRefreshSettings>(configuration.GetSection("Refresh"));

		var bearerToken = configuration["Bgg:BearerToken"];
		var bggBaseAddress = ResolveBggBaseAddress(configuration["Bgg:BaseUrl"]);

		services.AddHttpClient<IBggClient, BggHttpClient>(client =>
		{
			client.BaseAddress = bggBaseAddress;
			client.Timeout = TimeSpan.FromSeconds(30);
			client.DefaultRequestHeaders.Add("User-Agent", BggApiConstants.UserAgent);

			if (!string.IsNullOrWhiteSpace(bearerToken))
			{
				client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());
			}
		})
		.AddStandardResilienceHandler();

		services.TryAddSingleton(TimeProvider.System);
		services.TryAddSingleton<BggSearchDetailsCache>();

		if (runAvailabilityProbe)
		{
			AddAvailabilityProbe(services, bggBaseAddress, bearerToken);
		}

		return services;
	}

	private static void AddAvailabilityProbe(IServiceCollection services, Uri bggBaseAddress, string? bearerToken)
	{
		// Dedicated lightweight named HttpClient for availability probing — no Polly retry pipeline
		// so failures are detected immediately rather than after multiple backoff attempts.
		services.AddHttpClient(BggAvailabilityService._httpClientName, client =>
		{
			client.BaseAddress = bggBaseAddress;
			client.Timeout = TimeSpan.FromSeconds(10);
			client.DefaultRequestHeaders.Add("User-Agent", BggApiConstants.UserAgent);

			if (!string.IsNullOrWhiteSpace(bearerToken))
			{
				client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken.Trim());
			}
		});

		// Singleton — availability state is in-memory, intentionally resets on app restart
		services.AddSingleton<IBggAvailabilityService, BggAvailabilityService>();

		services.AddHostedService<BggBackgroundService>();
	}

	// The QA stack points Bgg:BaseUrl at a mock server. Production leaves it unset.
	private static Uri ResolveBggBaseAddress(string? configured)
	{
		return string.IsNullOrWhiteSpace(configured)
			? new Uri(BggApiConstants.BaseAddress)
			: new Uri(configured.Trim().TrimEnd('/') + "/");
	}
}