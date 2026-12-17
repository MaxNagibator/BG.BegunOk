using System.Diagnostics;
using System.Security.Claims;

namespace BG.BegunOk.WareHouse.Api;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string CorrelationHeader = "X-Correlation-ID";
    public const string ErrorHeader = "X-Error-ID";
    private static readonly object ErrorIdKey = new();
    private static readonly EventId RequestStarted = new(1000, "RequestStarted");
    private static readonly EventId RequestCompleted = new(1001, "RequestCompleted");

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetCorrelationId(context);
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(SetResponseHeaders, context);

        var userId = context.User.FindFirstValue("sub") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var startedAt = DateTimeOffset.UtcNow;
        var started = Stopwatch.GetTimestamp();
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });

        logger.LogInformation(RequestStarted, "HTTP request started at {TimestampUtc} {Method} {Path} {UserId} {CorrelationId}",
            startedAt, context.Request.Method, context.Request.Path.Value, userId, correlationId);

        var completed = false;
        try
        {
            await next(context);
            completed = true;
        }
        finally
        {
            var statusCode = completed || context.Response.HasStarted
                ? context.Response.StatusCode
                : StatusCodes.Status500InternalServerError;
            var errorId = statusCode >= 400 ? GetOrCreateErrorId(context) : null;
            var level = statusCode >= 500 ? LogLevel.Error : statusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
            logger.Log(level, RequestCompleted,
                "HTTP request completed at {TimestampUtc} {Method} {Path} {UserId} {CorrelationId} {StatusCode} {ElapsedMs} {ErrorId}",
                DateTimeOffset.UtcNow, context.Request.Method, context.Request.Path.Value, userId, correlationId,
                statusCode, Stopwatch.GetElapsedTime(started).TotalMilliseconds, errorId);
        }
    }

    public static string GetOrCreateErrorId(HttpContext context)
    {
        if (context.Items.TryGetValue(ErrorIdKey, out var value) && value is string errorId)
            return errorId;

        var id = Guid.NewGuid().ToString("N");
        context.Items[ErrorIdKey] = id;
        return id;
    }

    private static Task SetResponseHeaders(object state)
    {
        var context = (HttpContext)state;
        context.Response.Headers[CorrelationHeader] = context.TraceIdentifier;
        if (context.Response.StatusCode >= 400)
            context.Response.Headers[ErrorHeader] = GetOrCreateErrorId(context);

        return Task.CompletedTask;
    }

    private static string GetCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationHeader, out var values)
            && values.Count == 1 && values[0] is { Length: > 0 and <= 128 } id && IsValidId(id))
            return id;

        return Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    }

    private static bool IsValidId(string id)
    {
        foreach (var character in id)
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.' or ':'))
                return false;

        return true;
    }
}
