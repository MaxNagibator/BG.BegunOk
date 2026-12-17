using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests;

public sealed class RequestLogProvider : ILoggerProvider
{
    public ConcurrentQueue<KeyValuePair<EventId, IReadOnlyDictionary<string, object?>>> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName)
    {
        return new RequestTestLogger(Entries, categoryName.EndsWith(".RequestLoggingMiddleware", StringComparison.Ordinal));
    }

    public void Dispose()
    {
    }
}
