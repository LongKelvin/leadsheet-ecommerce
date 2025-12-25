using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.ValueObjects;
using System.Text;

namespace PaymentService.Api.Middleware;

/// <summary>
/// Middleware for handling idempotency keys to prevent duplicate request processing.
/// Checks for "Idempotency-Key" header and returns cached responses for duplicate requests.
/// </summary>
public sealed class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;
    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(24);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);

    public IdempotencyMiddleware(
        RequestDelegate next,
        ILogger<IdempotencyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService)
    {
        // Only process POST, PUT, PATCH requests (idempotent methods)
        if (context.Request.Method != HttpMethods.Post &&
            context.Request.Method != HttpMethods.Put &&
            context.Request.Method != HttpMethods.Patch)
        {
            await _next(context);
            return;
        }

        // Check for idempotency key header
        if (!context.Request.Headers.TryGetValue(IdempotencyKeyHeader, out var idempotencyKeyValue) ||
            string.IsNullOrWhiteSpace(idempotencyKeyValue))
        {
            // No idempotency key provided, proceed normally
            await _next(context);
            return;
        }

        var keyString = idempotencyKeyValue.ToString();

        // Validate idempotency key format
        if (!IdempotencyKey.TryCreate(keyString, out var idempotencyKey))
        {
            _logger.LogWarning("Invalid idempotency key format: {Key}", keyString);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "InvalidIdempotencyKey",
                message = "Idempotency key must contain only alphanumeric characters, hyphens, and underscores, and be max 255 characters."
            });
            return;
        }

        // Check if we have a cached response
        var cachedResponse = await idempotencyService.GetResponseAsync(idempotencyKey!.Value, context.RequestAborted);
        if (cachedResponse is not null)
        {
            _logger.LogInformation(
                "Returning cached response for idempotency key {Key} on {Method} {Path}",
                idempotencyKey.Value,
                context.Request.Method,
                context.Request.Path);

            // Return cached response
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.WriteAsync(cachedResponse, context.RequestAborted);
            return;
        }

        // Try to acquire lock for concurrent request prevention
        var lockAcquired = await idempotencyService.TryAcquireLockAsync(
            idempotencyKey.Value,
            LockDuration,
            context.RequestAborted);

        if (!lockAcquired)
        {
            // Another request is processing this key, return 409 Conflict
            _logger.LogWarning(
                "Concurrent request detected for idempotency key {Key} on {Method} {Path}",
                idempotencyKey.Value,
                context.Request.Method,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "ConcurrentRequest",
                message = "A request with this idempotency key is currently being processed. Please retry in a few moments."
            });
            return;
        }

        try
        {
            // Capture the response
            var originalBodyStream = context.Response.Body;

            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            // Process the request
            await _next(context);

            // Only cache successful responses (2xx)
            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
            {
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

                // Cache the response
                await idempotencyService.SetResponseAsync(
                    idempotencyKey.Value,
                    responseBody,
                    CacheExpiration,
                    context.RequestAborted);

                _logger.LogInformation(
                    "Cached response for idempotency key {Key} with expiration {Expiration}",
                    idempotencyKey.Value,
                    CacheExpiration);
            }

            // Copy the response back to the original stream
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;
        }
        finally
        {
            // Release the lock
            await idempotencyService.ReleaseLockAsync(idempotencyKey.Value, context.RequestAborted);
        }
    }
}
