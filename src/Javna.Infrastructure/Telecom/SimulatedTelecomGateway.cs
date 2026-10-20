using System.Diagnostics;
using Javna.Application.Abstractions;
using Javna.Domain.ValueObjects;
using Javna.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Javna.Infrastructure.Telecom;

/// <summary>
/// Carrier simulator used for local/dev environments: applies realistic latency and a configurable failure rate.
/// Replace with an SMPP/HTTP aggregator adapter in production by registering a different <see cref="ITelecomGateway"/>.
/// </summary>
public sealed class SimulatedTelecomGateway(IOptions<TelecomGatewayOptions> options, ILogger<SimulatedTelecomGateway> logger)
    : ITelecomGateway
{
    private static readonly string[] CarrierErrors = ["CARRIER_TIMEOUT", "NUMBER_UNREACHABLE", "SUBSCRIBER_ABSENT", "THROTTLED"];

    public async Task<TelecomDispatchResult> SendAsync(PhoneNumber recipient, string body, MessageChannel channel, string? attachmentUrl, CancellationToken cancellationToken = default)
    {
        var o = options.Value;
        var sw = Stopwatch.StartNew();
        await Task.Delay(Random.Shared.Next(o.MinLatencyMs, o.MaxLatencyMs + 1), cancellationToken);
        sw.Stop();

        if (Random.Shared.NextDouble() < o.FailureRate)
        {
            var error = CarrierErrors[Random.Shared.Next(CarrierErrors.Length)];
            logger.LogWarning("Carrier rejected {Channel} message to {Recipient}: {Error}", channel, recipient, error);
            return new TelecomDispatchResult(false, sw.ElapsedMilliseconds, null, error);
        }

        var reference = $"{channel.ToString().ToUpperInvariant()}-{Guid.NewGuid():N}"[..24];
        logger.LogInformation("Dispatched {Channel} to {Recipient} in {Latency} ms (ref {Ref})", channel, recipient, sw.ElapsedMilliseconds, reference);
        return new TelecomDispatchResult(true, sw.ElapsedMilliseconds, reference, null);
    }
}
