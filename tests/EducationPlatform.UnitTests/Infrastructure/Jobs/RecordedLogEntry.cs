using Microsoft.Extensions.Logging;

namespace EducationPlatform.UnitTests.Infrastructure.Jobs;

public sealed record RecordedLogEntry(
    LogLevel Level,
    string Message,
    Exception? Exception,
    IReadOnlyList<KeyValuePair<string, object?>> State);
