using Azure.Messaging.ServiceBus;
using Javna.Infrastructure.Options;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Javna.Functions.Functions;

/// <summary>
/// Inspects outbound-messages/$DeadLetterQueue every 10 minutes.
/// Uses peek (non-destructive) so it works against the Service Bus emulator,
/// which does not expose the management (ATOM) API.
/// </summary>
public sealed class DlqMonitorFunction(ServiceBusClient client, IOptions<ServiceBusOptions> options, ILogger<DlqMonitorFunction> logger)
{
    private const int PeekBatchSize = 250;
    private const int AlertThreshold = 10;

    [Function(nameof(DlqMonitorFunction))]
    public async Task Run([TimerTrigger("0 */10 * * * *")] TimerInfo timer, CancellationToken cancellationToken)
    {
        var queue = options.Value.QueueName;
        await using var receiver = client.CreateReceiver(queue, new ServiceBusReceiverOptions
        {
            SubQueue = SubQueue.DeadLetter,
            ReceiveMode = ServiceBusReceiveMode.PeekLock
        });

        var count = 0;
        Dictionary<string, int> reasons = [];
        long? fromSequence = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            var batch = await receiver.PeekMessagesAsync(PeekBatchSize, fromSequence, cancellationToken);
            if (batch.Count == 0) break;

            foreach (var msg in batch)
            {
                var reason = msg.DeadLetterReason ?? "Unknown";
                reasons[reason] = reasons.GetValueOrDefault(reason) + 1;
            }

            count += batch.Count;
            fromSequence = batch[^1].SequenceNumber + 1;
        }

        var breakdown = string.Join(", ", reasons.Select(kv => $"{kv.Key}={kv.Value}"));

        if (count >= AlertThreshold)
            logger.LogWarning("DLQ ALERT: {Queue}/$DeadLetterQueue holds {Count} messages [{Breakdown}]", queue, count, breakdown);
        else
            logger.LogInformation("DLQ check: {Queue}/$DeadLetterQueue holds {Count} messages [{Breakdown}]. Next run {Next}",
                queue, count, breakdown, timer.ScheduleStatus?.Next);
    }
}
