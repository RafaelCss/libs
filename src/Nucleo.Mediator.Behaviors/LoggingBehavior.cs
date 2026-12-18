using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Nucleo.Mediator.Behaviors;

/// <summary>Options for <see cref="LoggingBehavior{TRequest, TResponse}"/>.</summary>
public sealed class LoggingBehaviorOptions
{
    /// <summary>Level for requests that complete normally. Default: <see cref="LogLevel.Debug"/>.</summary>
    public LogLevel SuccessLevel { get; set; } = LogLevel.Debug;

    /// <summary>Level for requests rejected with a <see cref="RequestValidationException"/>. Default: <see cref="LogLevel.Information"/>.</summary>
    public LogLevel ValidationFailureLevel { get; set; } = LogLevel.Information;

    /// <summary>
    /// Requests that take at least this long are logged as <see cref="LogLevel.Warning"/>.
    /// Default: 500 ms. <see langword="null"/> disables the check.
    /// </summary>
    public TimeSpan? SlowRequestThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
}

/// <summary>
/// Logs the name, duration and outcome of every request. It never logs the request's contents, which
/// may hold personal data. Register it first so it also covers the other behaviors.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly LoggingBehaviorOptions _options;

    /// <summary>Creates the behavior. <paramref name="options"/> defaults to <see cref="LoggingBehaviorOptions"/>'s defaults.</summary>
    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger, LoggingBehaviorOptions? options = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options ?? new LoggingBehaviorOptions();
    }

    /// <inheritdoc />
    public async Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var start = Stopwatch.GetTimestamp();
        try
        {
            var response = await next().ConfigureAwait(false);
            var elapsed = Stopwatch.GetElapsedTime(start);

            if (elapsed >= _options.SlowRequestThreshold)
                _logger.LogWarning("Request {RequestName} handled in {ElapsedMilliseconds:0} ms (slow)", requestName, elapsed.TotalMilliseconds);
            else
                _logger.Log(_options.SuccessLevel, "Request {RequestName} handled in {ElapsedMilliseconds:0} ms", requestName, elapsed.TotalMilliseconds);

            return response;
        }
        catch (RequestValidationException ex)
        {
            _logger.Log(_options.ValidationFailureLevel, "Request {RequestName} rejected by validation: {Errors}",
                requestName, string.Join(", ", ex.Errors.Keys));
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Request {RequestName} canceled after {ElapsedMilliseconds:0} ms",
                requestName, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Request {RequestName} failed after {ElapsedMilliseconds:0} ms",
                requestName, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            throw;
        }
    }
}
