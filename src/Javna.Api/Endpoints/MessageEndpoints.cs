using Javna.Api.Infrastructure;
using Javna.Application.Messages.Commands.SubmitMessage;
using Javna.Application.Messages.Queries.GetDeliveryLogs;
using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Javna.Api.Endpoints;

public static class MessageEndpoints
{
    public const string ApiKeyHeader = "X-Api-Key";
    public const string CorrelationHeader = "X-Correlation-Id";

    public static IEndpointRouteBuilder MapMessageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/messages").WithTags("Messages");

        group.MapPost("/dispatch", DispatchAsync)
            .DisableAntiforgery() // API-key authenticated machine-to-machine endpoint.
            .Produces<DispatchAcceptedResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status402PaymentRequired)
            .WithName("DispatchMessage")
            .WithSummary("Dispatch outbound message")
            .WithDescription("Submits a message (SMS, WhatsApp, Viber) with optional media file upload stream to the message queue.");

        group.MapGet("/logs/{recipient}", GetLogsAsync)
            .Produces<IReadOnlyList<DeliveryReceiptLog>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithName("GetDeliveryLogs")
            .WithSummary("Query delivery receipt logs")
            .WithDescription("Retrieves Cosmos DB delivery receipts for a recipient phone number.");

        return app;
    }

    private static async Task<IResult> DispatchAsync(
        HttpContext http,
        [FromHeader(Name = ApiKeyHeader)] string? apiKey,
        [FromForm] Guid? clientId,
        [FromForm] string recipient,
        [FromForm] string body,
        [FromForm] MessageChannel? channel,
        IFormFile? attachment,
        ISender sender,
        CancellationToken ct)
    {
        var correlationId = http.Request.Headers[CorrelationHeader].FirstOrDefault() is { Length: > 0 } cid
            ? cid
            : http.TraceIdentifier;

        await using var stream = attachment?.OpenReadStream();

        var command = new SubmitMessageCommand(
            ClientId: clientId,
            ApiKey: apiKey,
            RecipientPhone: recipient,
            Body: body,
            AttachmentStream: stream,
            ContentType: attachment?.ContentType,
            FileName: attachment?.FileName,
            FileLength: attachment?.Length,
            Channel: channel ?? MessageChannel.Sms,
            CorrelationId: correlationId);

        var result = await sender.Send(command, ct);

        http.Response.Headers[CorrelationHeader] = correlationId;
        return result.Match(
            ok => Results.Accepted($"/api/v1/messages/logs/{Uri.EscapeDataString(recipient)}",
                new DispatchAcceptedResponse(ok.TransactionId, ok.CorrelationId, ok.Status.ToString())),
            err => err.ToProblem());
    }

    private static async Task<IResult> GetLogsAsync(string recipient, ISender sender, CancellationToken ct, int take = 100)
    {
        var result = await sender.Send(new GetDeliveryLogsQuery(recipient, take), ct);
        return result.Match(Results.Ok, err => err.ToProblem());
    }
}

public sealed record DispatchAcceptedResponse(Guid TransactionId, string CorrelationId, string Status);
