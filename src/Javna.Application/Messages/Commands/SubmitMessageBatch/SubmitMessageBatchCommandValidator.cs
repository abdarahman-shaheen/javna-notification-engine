using FluentValidation;
using Javna.Domain.ValueObjects;

namespace Javna.Application.Messages.Commands.SubmitMessageBatch;

public sealed class SubmitMessageBatchCommandValidator : AbstractValidator<SubmitMessageBatchCommand>
{
    public const long MaxAttachmentBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes =
        ["image/jpeg", "image/png", "image/gif", "application/pdf", "video/mp4", "audio/mpeg"];

    public SubmitMessageBatchCommandValidator()
    {
        RuleFor(x => x.ApiKey).NotEmpty().WithMessage("API key is required.");

        RuleFor(x => x.RecipientNumber)
            .NotEmpty()
            .Must(PhoneNumber.IsValid).WithMessage("Recipient must be a valid E.164 phone number (e.g. +962791234567).");

        RuleFor(x => x.Body)
            .NotEmpty()
            .MaximumLength(1600);

        RuleFor(x => x.Channel).IsInEnum();

        RuleFor(x => x.CorrelationId).NotEmpty().MaximumLength(128);

        When(x => x.Attachment is not null, () =>
        {
            RuleFor(x => x.Attachment!.Length)
                .GreaterThan(0).WithMessage("Attachment is empty.")
                .LessThanOrEqualTo(MaxAttachmentBytes).WithMessage($"Attachment exceeds {MaxAttachmentBytes / 1024 / 1024} MB.");

            RuleFor(x => x.Attachment!.ContentType)
                .Must(ct => AllowedContentTypes.Contains(ct)).WithMessage("Unsupported attachment content type.");

            RuleFor(x => x.Attachment!.FileName).NotEmpty().MaximumLength(255);

            RuleFor(x => x.Channel)
                .NotEqual(MessageChannel.Sms).WithMessage("Media attachments are not supported on the SMS channel.");
        });
    }
}
