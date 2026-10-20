using Javna.Domain.Common;
using Javna.Domain.ValueObjects;

namespace Javna.Domain.Events;

public sealed record MessageReceivedEvent(Guid MessageId, Guid ClientId, string Recipient) : IDomainEvent
{
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}

public sealed record MessageStatusChangedEvent(Guid MessageId, MessageStatus From, MessageStatus To) : IDomainEvent
{
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}
