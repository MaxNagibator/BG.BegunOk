using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests;

public sealed class RequestTestLogger(
    ConcurrentQueue<KeyValuePair<EventId, IReadOnlyDictionary<string, object?>>> entries, bool enabled) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return enabled;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (enabled && state is IEnumerable<KeyValuePair<string, object?>> properties)
            entries.Enqueue(new(eventId, new Dictionary<string, object?>(properties)));
    }
}
