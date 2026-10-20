using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using Javna.Application.Abstractions;
using Javna.Infrastructure.Cosmos;
using Javna.Infrastructure.Messaging;
using Javna.Infrastructure.Options;
using Javna.Infrastructure.Persistence;
using Javna.Infrastructure.Storage;
using Javna.Infrastructure.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Javna.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool runInitializer = false) =>
        AddInfrastructureServices(services, configuration, runInitializer);

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration, bool runInitializer = false)
    {
        // ---- SQL Server ----
        var sql = configuration.GetConnectionString("SqlServer")
                  ?? throw new InvalidOperationException("ConnectionStrings:SqlServer is not configured.");
        services.AddDbContext<ApplicationDbContext>(o =>
            o.UseSqlServer(sql, s => s.EnableRetryOnFailure(5)));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // ---- Options ----
        services.Configure<BlobStorageOptions>(configuration.GetSection(BlobStorageOptions.Section));
        services.Configure<ServiceBusOptions>(configuration.GetSection(ServiceBusOptions.Section));
        services.Configure<CosmosOptions>(configuration.GetSection(CosmosOptions.Section));
        services.Configure<TelecomGatewayOptions>(configuration.GetSection(TelecomGatewayOptions.Section));

        // ---- Blob (Azurite) ----
        services.AddSingleton(sp => new BlobServiceClient(sp.GetRequiredService<IOptions<BlobStorageOptions>>().Value.ConnectionString));
        services.AddSingleton<BlobStorageService>();
        services.AddSingleton<IBlobStorageService>(sp => sp.GetRequiredService<BlobStorageService>());

        // ---- Service Bus (emulator) ----
        services.AddSingleton(sp =>
        {
            var cs = sp.GetRequiredService<IOptions<ServiceBusOptions>>().Value.ConnectionString;
            if (string.IsNullOrWhiteSpace(cs)) cs = configuration["ServiceBusConnectionString"];
            return new ServiceBusClient(cs ?? throw new InvalidOperationException("ServiceBus:ConnectionString is not configured."));
        });
        services.AddSingleton<IMessageBusPublisher, ServiceBusPublisher>();

        // ---- Cosmos DB (emulator) ----
        services.AddSingleton(sp => CosmosLogRepository.CreateClient(sp.GetRequiredService<IOptions<CosmosOptions>>().Value));
        services.AddSingleton<CosmosLogRepository>();
        services.AddSingleton<ICosmosLogRepository>(sp => sp.GetRequiredService<CosmosLogRepository>());

        // ---- Telecom ----
        services.AddSingleton<ITelecomGateway, SimulatedTelecomGateway>();

        if (runInitializer)
            services.AddHostedService<InfrastructureInitializer>();

        return services;
    }
}
