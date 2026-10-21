using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Javna.Application.Contracts;
using Javna.Application.Messages.Commands.ProcessOutboundMessage;
using Javna.Domain.Common;
using Javna.Infrastructure.Messaging;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Javna.Functions.Functions;

public sealed class ProcessOutboundMessageFunction(ISender sender, ILogger<ProcessOutboundMessageFunction> logger)
{
    [Function(nameof(ProcessOutboundMessageFunction))]
    public async Task Run(
        [ServiceBusTrigger("outbound-messages", Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["MessageId"] = message.MessageId,
            ["CorrelationId"] = message.CorrelationId ?? string.Empty
        });

        OutboundMessageEvent? payload;
        try
        {
            payload = message.Body.ToObjectFromJson<OutboundMessageEvent>(MessagingJson.Options);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Poison message {MessageId}: cannot deserialize payload.", message.MessageId);
            await messageActions.DeadLetterMessageAsync(message, deadLetterReason: "DeserializationFailed",
                deadLetterErrorDescription: ex.Message, cancellationToken: cancellationToken);
            return;
        }

        if (payload is null)
        {
            await messageActions.DeadLetterMessageAsync(message, deadLetterReason: "EmptyPayload", cancellationToken: cancellationToken);
            return;
        }

        // SIMULATION: Trigger DLQ for numbers containing "0000"
        if (payload.RecipientNumber.Contains("0000"))
        {
            logger.LogWarning(">>> Simulating telecom failure for {Recipient}. Delivery attempt #{DeliveryCount} of 5",
                payload.RecipientNumber, message.DeliveryCount);
            throw new InvalidOperationException($"Carrier unreachable: aggregator timeout for {payload.RecipientNumber} (Attempt #{message.DeliveryCount})");
        }

        var result = await sender.Send(new ProcessOutboundMessageCommand(payload, message.DeliveryCount), cancellationToken);

        if (result.IsFailure && result.Error.Type == ErrorType.NotFound)
        {
            await messageActions.DeadLetterMessageAsync(message, deadLetterReason: result.Error.Code,
                deadLetterErrorDescription: result.Error.Description, cancellationToken: cancellationToken);
            return;
        }

        if (result.IsFailure)
            // Transient failure: throwing abandons the message so Service Bus retries until MaxDeliveryCount → DLQ.
            throw new InvalidOperationException($"{result.Error.Code}: {result.Error.Description}");

        await messageActions.CompleteMessageAsync(message, cancellationToken);
        logger.LogInformation("Message {MessageId} processed with status {Status} in {Latency} ms",
            payload.MessageId, result.Value.Status, result.Value.LatencyMs);
    }
}
