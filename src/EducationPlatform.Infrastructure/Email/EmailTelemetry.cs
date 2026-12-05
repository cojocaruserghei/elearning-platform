using System.Diagnostics.Metrics;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Email metrics (spec 009 contracts/email-outbox.md "Telemetry"). ServiceDefaults registers
/// <see cref="MeterName"/>.
/// </summary>
public static class EmailTelemetry
{
    public const string MeterName = "EducationPlatform.Email";

    public const string TemplateTag = "template";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> Sent =
        Meter.CreateCounter<long>("email.sent", description: "Emails accepted by the mail server.");

    private static readonly Counter<long> Retried =
        Meter.CreateCounter<long>("email.retried", description: "Email attempts that failed and will be retried.");

    private static readonly Counter<long> Failed =
        Meter.CreateCounter<long>("email.failed", description: "Emails that failed for good.");

    public static void RecordSent(string template) =>
        Sent.Add(1, new KeyValuePair<string, object?>(TemplateTag, template));

    public static void RecordRetried(string template) =>
        Retried.Add(1, new KeyValuePair<string, object?>(TemplateTag, template));

    public static void RecordFailed(string template) =>
        Failed.Add(1, new KeyValuePair<string, object?>(TemplateTag, template));
}
