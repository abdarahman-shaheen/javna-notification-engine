using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Javna.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Client> Clients { get; }
    DbSet<MessageRequest> MessageRequests { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IBlobStorageService
{
    /// <summary>Uploads a stream and returns the absolute blob URI.</summary>
    Task<Uri> UploadAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Returns a time-limited read URI for an existing blob.</summary>
    Task<Uri> GetReadUriAsync(string blobName, TimeSpan validFor, CancellationToken cancellationToken = default);
}

public interface IMessageBusPublisher
{
    Task PublishAsync<T>(T payload, string correlationId, string messageId, CancellationToken cancellationToken = default)
        where T : class;
}

public interface ICosmosLogRepository
{
    Task InsertAsync(DeliveryReceiptLog log, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeliveryReceiptLog>> GetByRecipientAsync(string recipientId, int maxItems = 100, CancellationToken cancellationToken = default);
}

public sealed record TelecomDispatchResult(bool Success, long LatencyMs, string? ProviderReference, string? ErrorReason);

/// <summary>Gateway to the downstream telecom carrier (SMPP/HTTP aggregator).</summary>
public interface ITelecomGateway
{
    Task<TelecomDispatchResult> SendAsync(PhoneNumber recipient, string body, MessageChannel channel, string? attachmentUrl, CancellationToken cancellationToken = default);
}
