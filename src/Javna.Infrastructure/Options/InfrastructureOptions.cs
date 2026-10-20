namespace Javna.Infrastructure.Options;

public sealed class BlobStorageOptions
{
    public const string Section = "BlobStorage";
    public string ConnectionString { get; set; } = "UseDevelopmentStorage=true";
    public string ContainerName { get; set; } = "message-media";
}

public sealed class ServiceBusOptions
{
    public const string Section = "ServiceBus";
    public string ConnectionString { get; set; } = string.Empty;
    public string QueueName { get; set; } = "outbound-messages";
}

public sealed class CosmosOptions
{
    public const string Section = "Cosmos";
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "javna";
    public string ContainerName { get; set; } = "delivery-logs";
    /// <summary>Bypass TLS validation &amp; force gateway mode for the local emulator. NEVER enable in production.</summary>
    public bool UseEmulator { get; set; }
    public int ThroughputRus { get; set; } = 400;
}

public sealed class TelecomGatewayOptions
{
    public const string Section = "TelecomGateway";
    public int MinLatencyMs { get; set; } = 50;
    public int MaxLatencyMs { get; set; } = 750;
    public double FailureRate { get; set; } = 0.05;
}
