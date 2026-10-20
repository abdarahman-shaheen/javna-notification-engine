using Javna.Domain.Common;
using Javna.Domain.ValueObjects;
using MediatR;

namespace Javna.Application.Messages.Commands.SubmitMessage;

public sealed record SubmitMessageCommand(
    Guid? ClientId,
    string? ApiKey,
    string RecipientPhone,
    string Body,
    Stream? AttachmentStream,
    string? ContentType,
    string? FileName,
    long? FileLength = null,
    MessageChannel Channel = MessageChannel.Sms,
    string? CorrelationId = null) : IRequest<Result<SubmitMessageResponse>>;

public sealed record SubmitMessageResponse(Guid TransactionId, string CorrelationId, MessageStatus Status);
