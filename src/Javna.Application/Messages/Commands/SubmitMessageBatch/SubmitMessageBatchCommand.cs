using Javna.Domain.Common;
using Javna.Domain.ValueObjects;
using MediatR;

namespace Javna.Application.Messages.Commands.SubmitMessageBatch;

public sealed record MessageAttachment(Stream Content, string FileName, string ContentType, long Length);

public sealed record SubmitMessageBatchCommand(
    string ApiKey,
    string RecipientNumber,
    string Body,
    MessageChannel Channel,
    MessageAttachment? Attachment,
    string CorrelationId) : IRequest<Result<SubmitMessageBatchResponse>>;

public sealed record SubmitMessageBatchResponse(Guid TransactionId, string CorrelationId, MessageStatus Status);
