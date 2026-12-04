using Microsoft.Extensions.Logging;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

/// <summary>
/// Keeps every log call so tests can check level, message, exception and structured values.
/// </summary>
public sealed class RecordingLogger<T> : ILogger<T>
{
    public List<RecordedLogEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
        Entries.Add(new RecordedLogEntry(logLevel, formatter(state, exception), exception, values.ToList()));
    }
}
