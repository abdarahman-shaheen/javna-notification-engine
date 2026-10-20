using Javna.Application.Abstractions;
using Javna.Application.Common;
using Javna.Application.Contracts;
using Javna.Domain.Common;
using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Javna.Application.Messages.Commands.SubmitMessage;

public sealed class SubmitMessageCommandHandler(
    IApplicationDbContext db,
    IBlobStorageService blobStorage,
    IMessageBusPublisher publisher,
    ILogger<SubmitMessageCommandHandler> logger)
    : IRequestHandler<SubmitMessageCommand, Result<SubmitMessageResponse>>
{
    public const decimal UnitPrice = 0.05m;

    public async Task<Result<SubmitMessageResponse>> Handle(SubmitMessageCommand request, CancellationToken cancellationToken)
    {
        Client? client;
        if (request.ClientId.HasValue)
        {
            client = await db.Clients.FirstOrDefaultAsync(c => c.Id == request.ClientId.Value, cancellationToken);
        }
        else
        {
            client = await db.Clients.FirstOrDefaultAsync(c => c.ApiKey == request.ApiKey, cancellationToken);
        }

        if (client is null)
            return Errors.InvalidApiKey;

        if (!client.CanAfford(UnitPrice))
            return Errors.InsufficientBalance;

        var correlationId = !string.IsNullOrWhiteSpace(request.CorrelationId) 
            ? request.CorrelationId 
            : Guid.NewGuid().ToString("N");

        var message = new MessageRequest(
            client.Id, 
            PhoneNumber.Create(request.RecipientPhone),
            request.Body, 
            request.Channel, 
            correlationId);

        if (request.AttachmentStream is not null && !string.IsNullOrWhiteSpace(request.FileName))
        {
            var contentType = request.ContentType ?? "application/octet-stream";
            var uri = await blobStorage.UploadAsync(request.AttachmentStream, request.FileName, contentType, cancellationToken);
            message.AttachMedia(uri.ToString());
        }

        client.Debit(UnitPrice);
        db.MessageRequests.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        var @event = new OutboundMessageEvent(
            message.Id, 
            client.Id, 
            message.RecipientNumber.Value, 
            message.Body,
            message.Channel, 
            message.AttachmentUrl, 
            message.CorrelationId, 
            DateTime.UtcNow);

        try
        {
            await publisher.PublishAsync(@event, message.CorrelationId, message.Id.ToString(), cancellationToken);
            message.MarkQueued();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to enqueue message {MessageId}; refunding client {ClientId}", message.Id, client.Id);
            message.MarkFailed("Queue publish failure");
            client.Credit(UnitPrice);
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        await db.SaveChangesAsync(cancellationToken);

        return new SubmitMessageResponse(message.Id, message.CorrelationId, message.Status);
    }
}
