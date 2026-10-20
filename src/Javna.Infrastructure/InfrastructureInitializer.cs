using Javna.Domain.Entities;
using Javna.Infrastructure.Cosmos;
using Javna.Infrastructure.Persistence;
using Javna.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Javna.Infrastructure;

/// <summary>Provisions SQL schema, blob container and Cosmos container on startup (development convenience).</summary>
public sealed class InfrastructureInitializer(IServiceProvider services, ILogger<InfrastructureInitializer> logger) : IHostedService
{
    public const string DevApiKey = "dev-api-key-0001";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        try
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync(cancellationToken);
            if (!await db.Clients.IgnoreQueryFilters().AnyAsync(c => c.ApiKey == DevApiKey, cancellationToken))
            {
                db.Clients.Add(new Client("Development Client", DevApiKey, 1000m));
                await db.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Seeded development client with API key {ApiKey}", DevApiKey);
            }

            await sp.GetRequiredService<BlobStorageService>().EnsureContainerAsync(cancellationToken);
            await sp.GetRequiredService<CosmosLogRepository>().EnsureCreatedAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Infrastructure initialization failed. Are the docker-compose emulators running?");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
