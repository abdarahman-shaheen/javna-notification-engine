using FluentValidation;
using Javna.Application.Abstractions;
using Javna.Domain.Common;
using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using MediatR;

namespace Javna.Application.Messages.Queries.GetDeliveryLogs;

public sealed record GetDeliveryLogsQuery(string RecipientNumber, int MaxItems = 100) : IRequest<Result<IReadOnlyList<DeliveryReceiptLog>>>;

public sealed class GetDeliveryLogsQueryValidator : AbstractValidator<GetDeliveryLogsQuery>
{
    public GetDeliveryLogsQueryValidator()
    {
        RuleFor(x => x.RecipientNumber).Must(PhoneNumber.IsValid).WithMessage("Recipient must be a valid E.164 phone number.");
        RuleFor(x => x.MaxItems).InclusiveBetween(1, 1000);
    }
}

public sealed class GetDeliveryLogsQueryHandler(ICosmosLogRepository repository)
    : IRequestHandler<GetDeliveryLogsQuery, Result<IReadOnlyList<DeliveryReceiptLog>>>
{
    public async Task<Result<IReadOnlyList<DeliveryReceiptLog>>> Handle(GetDeliveryLogsQuery request, CancellationToken cancellationToken)
    {
        var recipient = PhoneNumber.Create(request.RecipientNumber).Value;
        var logs = await repository.GetByRecipientAsync(recipient, request.MaxItems, cancellationToken);
        return Result.Success(logs);
    }
}
