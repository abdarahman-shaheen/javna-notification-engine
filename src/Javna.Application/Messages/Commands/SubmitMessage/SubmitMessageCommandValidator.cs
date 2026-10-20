using FluentValidation;
using Javna.Domain.ValueObjects;

namespace Javna.Application.Messages.Commands.SubmitMessage;

public sealed class SubmitMessageCommandValidator : AbstractValidator<SubmitMessageCommand>
{
    public const long MaxAttachmentBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes =
        ["image/jpeg", "image/png", "image/gif", "application/pdf", "video/mp4", "audio/mpeg"];

    public SubmitMessageCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => x.ClientId.HasValue || !string.IsNullOrWhiteSpace(x.ApiKey))
            .WithMessage("Either ClientId or ApiKey must be provided.");

        RuleFor(x => x.RecipientPhone)
            .NotEmpty()
            .Must(PhoneNumber.IsValid).WithMessage("RecipientPhone must be a valid E.164 phone number (e.g. +962791234567).");

        RuleFor(x => x.Body)
            .NotEmpty()
            .MaximumLength(1600);

        RuleFor(x => x.Channel).IsInEnum();

        When(x => x.AttachmentStream is not null, () =>
        {
            RuleFor(x => x.FileName)
                .NotEmpty().WithMessage("FileName is required when AttachmentStream is provided.")
                .MaximumLength(255);

            RuleFor(x => x.ContentType)
                .NotEmpty().WithMessage("ContentType is required when AttachmentStream is provided.")
                .Must(ct => AllowedContentTypes.Contains(ct!))
                .WithMessage("Unsupported attachment content type.");

            When(x => x.FileLength.HasValue, () =>
            {
                RuleFor(x => x.FileLength!.Value)
                    .GreaterThan(0).WithMessage("Attachment is empty.")
                    .LessThanOrEqualTo(MaxAttachmentBytes).WithMessage($"Attachment exceeds {MaxAttachmentBytes / 1024 / 1024} MB.");
            });

            RuleFor(x => x.Channel)
                .NotEqual(MessageChannel.Sms).WithMessage("Media attachments are not supported on the SMS channel.");
        });
    }
}
