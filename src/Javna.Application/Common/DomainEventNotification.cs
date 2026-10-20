using Javna.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Javna.Application.Common;

/// <summary>Adapter wrapping dependency-free domain events as MediatR notifications.</summary>
public sealed record DomainEventNotification(IDomainEvent DomainEvent) : INotification;

public sealed class DomainEventLoggingHandler(ILogger<DomainEventLoggingHandler> logger)
    : INotificationHandler<DomainEventNotification>
{
    public Task Handle(DomainEventNotification notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Domain event {EventType}: {@Event}", notification.DomainEvent.GetType().Name, notification.DomainEvent);
        return Task.CompletedTask;
    }
}

public static class Errors
{
    public static readonly Error InvalidApiKey = new("Client.Unauthorized", "The supplied API key is invalid.", ErrorType.Unauthorized);
    public static readonly Error InsufficientBalance = new("Client.InsufficientBalance", "Client balance is insufficient for this request.", ErrorType.PaymentRequired);
    public static Error MessageNotFound(Guid id) => new("Message.NotFound", $"Message '{id}' was not found.", ErrorType.NotFound);
}
