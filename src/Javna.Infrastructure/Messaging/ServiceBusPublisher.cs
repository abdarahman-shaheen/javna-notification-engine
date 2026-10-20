using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Messaging.ServiceBus;
using Javna.Application.Abstractions;
using Javna.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Javna.Infrastructure.Messaging;

public static class MessagingJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}

public sealed class ServiceBusPublisher : IMessageBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusPublisher> _logger;

    public ServiceBusPublisher(ServiceBusClient client, IOptions<ServiceBusOptions> options, ILogger<ServiceBusPublisher> logger)
    {
        _sender = client.CreateSender(options.Value.QueueName);
        _logger = logger;
    }

    public async Task PublishAsync<T>(T payload, string correlationId, string messageId, CancellationToken cancellationToken = default)
        where T : class
    {
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(payload, MessagingJson.Options))
        {
            ContentType = "application/json",
            MessageId = messageId,
            CorrelationId = correlationId,
            Subject = typeof(T).Name,
            ApplicationProperties = { ["eventType"] = typeof(T).FullName }
        };

        await _sender.SendMessageAsync(message, cancellationToken);
        _logger.LogInformation("Published {EventType} {MessageId} to {Queue}", typeof(T).Name, messageId, _sender.EntityPath);
    }

    public ValueTask DisposeAsync() => _sender.DisposeAsync();
}
