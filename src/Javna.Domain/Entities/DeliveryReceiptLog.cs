using Javna.Domain.ValueObjects;

namespace Javna.Domain.Entities;

/// <summary>
/// Cosmos DB document model. Partition key: <c>/recipientId</c>.
/// Serialized with camelCase, so <see cref="Id"/> maps to Cosmos' required <c>id</c>.
/// </summary>
public sealed record DeliveryReceiptLog(
    string Id,
    Guid MessageId,
    string RecipientId,
    MessageStatus Status,
    long LatencyMs,
    DateTime Timestamp,
    string? ErrorReason)
{
    public static DeliveryReceiptLog Create(Guid messageId, string recipientId, MessageStatus status, long latencyMs, string? errorReason = null) =>
        new(Guid.NewGuid().ToString("N"), messageId, recipientId, status, latencyMs, DateTime.UtcNow, errorReason);
}
