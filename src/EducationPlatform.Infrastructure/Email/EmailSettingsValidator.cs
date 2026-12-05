using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Validates <see cref="EmailSettings"/> on start (spec 009 contracts/configuration.md). Outside
/// Development the SMTP host and From address are required and the connection must use TLS.
/// </summary>
public sealed class EmailSettingsValidator(IHostEnvironment environment)
    : IValidateOptions<EmailSettings>
{
    public ValidateOptionsResult Validate(string? name, EmailSettings options)
    {
        var errors = new List<string>();
        var isDevelopment = environment.IsDevelopment();

        if (string.IsNullOrWhiteSpace(options.Smtp.Host))
        {
            if (!isDevelopment)
            {
                errors.Add("Email:Smtp:Host is required outside Development.");
            }
        }

        if (options.Smtp.Port is < 1 or > 65535)
        {
            errors.Add("Email:Smtp:Port must be between 1 and 65535.");
        }

        if (!Enum.IsDefined(options.Smtp.Security))
        {
            errors.Add("Email:Smtp:Security must be None, StartTls, SslOnConnect or Auto.");
        }
        else if (options.Smtp.Security == SmtpSecurity.None && !isDevelopment)
        {
            errors.Add("Email:Smtp:Security cannot be None outside Development.");
        }

        if (string.IsNullOrWhiteSpace(options.From.Address))
        {
            if (!isDevelopment)
            {
                errors.Add("Email:From:Address is required outside Development.");
            }
        }
        else if (!IsValidAddress(options.From.Address))
        {
            errors.Add("Email:From:Address must be a valid email address.");
        }

        if (string.IsNullOrWhiteSpace(options.From.Name) ||
            options.From.Name.Length > FromSettings.NameMaxLength)
        {
            errors.Add("Email:From:Name is required and at most 100 characters.");
        }

        if (!Uri.TryCreate(options.PublicBaseUrl, UriKind.Absolute, out var baseUrl) ||
            baseUrl.Scheme is not ("http" or "https"))
        {
            errors.Add("Email:PublicBaseUrl is required and must be an absolute http or https URL.");
        }

        var sending = options.Sending;

        if (sending.BatchSize is < 1 or > 1000)
        {
            errors.Add("Email:Sending:BatchSize must be between 1 and 1000.");
        }

        if (sending.MaxPerMinute is < 1 or > 100_000)
        {
            errors.Add("Email:Sending:MaxPerMinute must be between 1 and 100000.");
        }

        if (sending.MaxAttempts is < 1 or > 10)
        {
            errors.Add("Email:Sending:MaxAttempts must be between 1 and 10.");
        }

        var delays = sending.EffectiveRetryDelays;
        if (delays.Count < sending.MaxAttempts - 1)
        {
            errors.Add("Email:Sending:RetryDelays needs at least MaxAttempts - 1 entries.");
        }

        if (delays.Any(delay => delay <= TimeSpan.Zero))
        {
            errors.Add("Email:Sending:RetryDelays entries must be positive.");
        }

        if (sending.ClaimTimeout < TimeSpan.FromMinutes(1) || sending.ClaimTimeout > TimeSpan.FromMinutes(60))
        {
            errors.Add("Email:Sending:ClaimTimeout must be between 1 and 60 minutes.");
        }

        if (options.Retention < TimeSpan.FromDays(1))
        {
            errors.Add("Email:Retention must be at least 1 day.");
        }

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }

    private static bool IsValidAddress(string address) =>
        MailAddress.TryCreate(address.Trim(), out var parsed) &&
        parsed.Address == address.Trim();
}
