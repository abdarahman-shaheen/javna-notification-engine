using Javna.Application.Abstractions;
using Javna.Application.Common;
using Javna.Application.Contracts;
using Javna.Domain.Common;
using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Javna.Application.Messages.Commands.ProcessOutboundMessage;

public sealed record ProcessOutboundMessageCommand(OutboundMessageEvent Event, int DeliveryCount) : IRequest<Result<DeliveryReceiptLog>>;

public sealed class ProcessOutboundMessageCommandHandler(
    IApplicationDbContext db,
    ITelecomGateway gateway,
    ICosmosLogRepository logs,
    ILogger<ProcessOutboundMessageCommandHandler> logger)
    : IRequestHandler<ProcessOutboundMessageCommand, Result<DeliveryReceiptLog>>
{
    public async Task<Result<DeliveryReceiptLog>> Handle(ProcessOutboundMessageCommand request, CancellationToken cancellationToken)
    {
        var evt = request.Event;
        var message = await db.MessageRequests.FirstOrDefaultAsync(m => m.Id == evt.MessageId, cancellationToken);
        if (message is null)
            return Errors.MessageNotFound(evt.MessageId);

        // Idempotency: Service Bus is at-least-once.
        if (message.Status is MessageStatus.Dispatched or MessageStatus.Failed)
        {
            logger.LogInformation("Message {MessageId} already finalized as {Status}; skipping.", message.Id, message.Status);
            return DeliveryReceiptLog.Create(message.Id, evt.RecipientNumber, message.Status, 0, message.FailureReason);
        }

        message.MarkProcessing();
        await db.SaveChangesAsync(cancellationToken);

        var result = await gateway.SendAsync(message.RecipientNumber, message.Body, message.Channel, message.AttachmentUrl, cancellationToken);

        if (result.Success)
            message.MarkDispatched();
        else
            message.MarkFailed(result.ErrorReason ?? "Unknown carrier error");

        await db.SaveChangesAsync(cancellationToken);

        var receipt = DeliveryReceiptLog.Create(message.Id, evt.RecipientNumber, message.Status, result.LatencyMs, result.ErrorReason);
        await logs.InsertAsync(receipt, cancellationToken);
        return receipt;
    }
}
