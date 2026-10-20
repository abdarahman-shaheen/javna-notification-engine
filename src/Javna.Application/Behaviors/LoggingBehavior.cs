using System.Diagnostics;
using Javna.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Javna.Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        logger.LogInformation("Handling {RequestName}", name);
        var sw = Stopwatch.StartNew();
        try
        {
            var response = await next();
            sw.Stop();

            if (response is Result { IsFailure: true } failed)
                logger.LogWarning("{RequestName} failed in {Elapsed} ms: {ErrorCode} - {ErrorDescription}",
                    name, sw.ElapsedMilliseconds, failed.Error.Code, failed.Error.Description);
            else
                logger.LogInformation("Handled {RequestName} in {Elapsed} ms", name, sw.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{RequestName} threw after {Elapsed} ms", name, sw.ElapsedMilliseconds);
            throw;
        }
    }
}
