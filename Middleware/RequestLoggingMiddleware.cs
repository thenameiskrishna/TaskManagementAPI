using System.Diagnostics;

namespace TaskManagementAPI.Middleware;

public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8].ToUpper();

        context.Response.Headers["X-Request-Id"] = requestId;

        logger.LogInformation(
            "[{RequestId}] {Method} {Path}{QueryString} started",
            requestId,
            context.Request.Method,
            context.Request.Path,
            context.Request.QueryString);

        await next(context);

        sw.Stop();

        var level = context.Response.StatusCode >= 500
            ? LogLevel.Error
            : context.Response.StatusCode >= 400
                ? LogLevel.Warning
                : LogLevel.Information;

        logger.Log(level,
            "[{RequestId}] {Method} {Path} → {StatusCode} in {Elapsed}ms",
            requestId,
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            sw.ElapsedMilliseconds);
    }
}
