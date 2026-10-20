using Javna.Domain.ValueObjects;

namespace Javna.Application.Contracts;

/// <summary>Integration event published to the <c>outbound-messages</c> queue.</summary>
public sealed record OutboundMessageEvent(
    Guid MessageId,
    Guid ClientId,
    string RecipientNumber,
    string Body,
    MessageChannel Channel,
    string? AttachmentUrl,
    string CorrelationId,
    DateTime EnqueuedAtUtc)
{
    public const string QueueName = "outbound-messages";
}
