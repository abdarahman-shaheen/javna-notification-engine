using Javna.Application.Abstractions;
using Javna.Application.Common;
using Javna.Application.Contracts;
using Javna.Domain.Common;
using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Javna.Application.Messages.Commands.SubmitMessageBatch;

public sealed class SubmitMessageBatchCommandHandler(
    IApplicationDbContext db,
    IBlobStorageService blobStorage,
    IMessageBusPublisher publisher,
    ILogger<SubmitMessageBatchCommandHandler> logger)
    : IRequestHandler<SubmitMessageBatchCommand, Result<SubmitMessageBatchResponse>>
{
    public const decimal UnitPrice = 0.05m;

    public async Task<Result<SubmitMessageBatchResponse>> Handle(SubmitMessageBatchCommand request, CancellationToken cancellationToken)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.ApiKey == request.ApiKey, cancellationToken);
        if (client is null)
            return Errors.InvalidApiKey;

        if (!client.CanAfford(UnitPrice))
            return Errors.InsufficientBalance;

        var message = new MessageRequest(client.Id, PhoneNumber.Create(request.RecipientNumber),
            request.Body, request.Channel, request.CorrelationId);

        if (request.Attachment is { } attachment)
        {
            var uri = await blobStorage.UploadAsync(attachment.Content, attachment.FileName, attachment.ContentType, cancellationToken);
            message.AttachMedia(uri.ToString());
        }

        client.Debit(UnitPrice);
        db.MessageRequests.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        var @event = new OutboundMessageEvent(message.Id, client.Id, message.RecipientNumber.Value, message.Body,
            message.Channel, message.AttachmentUrl, message.CorrelationId, DateTime.UtcNow);

        try
        {
            await publisher.PublishAsync(@event, request.CorrelationId, message.Id.ToString(), cancellationToken);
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

        return new SubmitMessageBatchResponse(message.Id, message.CorrelationId, message.Status);
    }
}
