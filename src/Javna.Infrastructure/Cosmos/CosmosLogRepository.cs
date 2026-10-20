using System.Net;
using Javna.Application.Abstractions;
using Javna.Domain.Entities;
using Javna.Infrastructure.Options;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Javna.Infrastructure.Cosmos;

public sealed class CosmosLogRepository(CosmosClient client, IOptions<CosmosOptions> options, ILogger<CosmosLogRepository> logger)
    : ICosmosLogRepository
{
    public const string PartitionKeyPath = "/recipientId";
    private readonly CosmosOptions _options = options.Value;

    private Container Container => client.GetContainer(_options.DatabaseName, _options.ContainerName);

    public async Task InsertAsync(DeliveryReceiptLog log, CancellationToken cancellationToken = default)
    {
        var response = await Container.CreateItemAsync(log, new PartitionKey(log.RecipientId), cancellationToken: cancellationToken);
        logger.LogDebug("Inserted delivery log {LogId} ({RU} RU)", log.Id, response.RequestCharge);
    }

    public async Task<IReadOnlyList<DeliveryReceiptLog>> GetByRecipientAsync(string recipientId, int maxItems = 100, CancellationToken cancellationToken = default)
    {
        var query = Container.GetItemLinqQueryable<DeliveryReceiptLog>(
                requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(recipientId), MaxItemCount = maxItems })
            .Where(l => l.RecipientId == recipientId)
            .OrderByDescending(l => l.Timestamp)
            .Take(maxItems);

        List<DeliveryReceiptLog> results = [];
        using var iterator = query.ToFeedIterator();
        while (iterator.HasMoreResults)
            results.AddRange(await iterator.ReadNextAsync(cancellationToken));
        return results;
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken)
    {
        var db = await client.CreateDatabaseIfNotExistsAsync(_options.DatabaseName, cancellationToken: cancellationToken);
        var props = new ContainerProperties(_options.ContainerName, PartitionKeyPath) { DefaultTimeToLive = (int)TimeSpan.FromDays(90).TotalSeconds };
        var container = await db.Database.CreateContainerIfNotExistsAsync(props, _options.ThroughputRus, cancellationToken: cancellationToken);
        logger.LogInformation("Cosmos container {Db}/{Container} ready ({Status})", _options.DatabaseName, _options.ContainerName,
            container.StatusCode == HttpStatusCode.Created ? "created" : "existing");
    }

    public static CosmosClient CreateClient(CosmosOptions options)
    {
        var clientOptions = new CosmosClientOptions
        {
            ApplicationName = "Javna",
            SerializerOptions = new CosmosSerializationOptions { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase },
        };

        if (options.UseEmulator)
        {
            // Local Linux emulator uses a self-signed cert and only exposes the gateway endpoint.
            clientOptions.ConnectionMode = ConnectionMode.Gateway;
            clientOptions.LimitToEndpoint = true;
            clientOptions.HttpClientFactory = () => new HttpClient(new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            });
        }

        return new CosmosClient(options.ConnectionString, clientOptions);
    }
}
