using Javna.Domain.Common;
using Javna.Domain.Events;
using Javna.Domain.ValueObjects;

namespace Javna.Domain.Entities;

public sealed class MessageRequest : BaseEntity
{
    private MessageRequest() { } // EF Core

    public MessageRequest(Guid clientId, PhoneNumber recipient, string body, MessageChannel channel, string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(body);
        ClientId = clientId;
        RecipientNumber = recipient;
        Body = body;
        Channel = channel;
        CorrelationId = correlationId;
        Status = MessageStatus.Received;
        CreatedAt = DateTime.UtcNow;
        Raise(new MessageReceivedEvent(Id, clientId, recipient.Value));
    }

    public Guid ClientId { get; private set; }
    public Client? Client { get; private set; }
    public PhoneNumber RecipientNumber { get; private set; } = null!;
    public string Body { get; private set; } = string.Empty;
    public MessageChannel Channel { get; private set; }
    public MessageStatus Status { get; private set; }
    public string? AttachmentUrl { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public string? FailureReason { get; private set; }

    public void AttachMedia(string url) => AttachmentUrl = url;

    public void MarkQueued() => TransitionTo(MessageStatus.Queued, MessageStatus.Received);
    public void MarkProcessing() => TransitionTo(MessageStatus.Processing, MessageStatus.Queued, MessageStatus.Processing);
    public void MarkDispatched() => TransitionTo(MessageStatus.Dispatched, MessageStatus.Processing);

    public void MarkFailed(string reason)
    {
        FailureReason = reason;
        TransitionTo(MessageStatus.Failed, MessageStatus.Received, MessageStatus.Queued, MessageStatus.Processing);
    }

    private void TransitionTo(MessageStatus target, params MessageStatus[] allowedFrom)
    {
        if (!allowedFrom.Contains(Status))
            throw new InvalidOperationException($"Cannot transition message {Id} from {Status} to {target}.");
        var previous = Status;
        Status = target;
        if (previous != target)
            Raise(new MessageStatusChangedEvent(Id, previous, target));
    }
}
