using System.Diagnostics;

namespace TaskManagerApi.Middleware;

/// <summary>Logs the method, path, status code and duration of every request.</summary>
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        long start = Stopwatch.GetTimestamp();
        await next(context);

        logger.LogInformation(
            "{Method} {Path} returned {StatusCode} in {ElapsedMs:0} ms",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
}
