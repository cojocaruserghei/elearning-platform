using EducationPlatform.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class OutgoingEmailConfiguration : IEntityTypeConfiguration<OutgoingEmail>
{
    public void Configure(EntityTypeBuilder<OutgoingEmail> builder)
    {
        builder.ToTable("OutgoingEmails");

        builder.HasKey(email => email.Id);

        builder.Property(email => email.Id)
            .ValueGeneratedNever();

        builder.Property(email => email.Template)
            .IsRequired()
            .HasMaxLength(OutgoingEmail.TemplateMaxLength);

        builder.Property(email => email.ToAddress)
            .IsRequired()
            .HasMaxLength(OutgoingEmail.ToAddressMaxLength);

        builder.Property(email => email.ToName)
            .HasMaxLength(OutgoingEmail.ToNameMaxLength);

        builder.Property(email => email.Language)
            .IsRequired()
            .HasMaxLength(OutgoingEmail.LanguageMaxLength);

        builder.Property(email => email.ModelJson)
            .HasColumnType("jsonb");

        builder.Property(email => email.UnsubscribeUrl)
            .HasMaxLength(OutgoingEmail.UnsubscribeUrlMaxLength);

        builder.Property(email => email.UnsubscribePageUrl)
            .HasMaxLength(OutgoingEmail.UnsubscribeUrlMaxLength);

        builder.Ignore(email => email.FooterUnsubscribeUrl);

        builder.Property(email => email.Status)
            .HasConversion<int>();

        builder.Property(email => email.LastError)
            .HasMaxLength(OutgoingEmail.LastErrorMaxLength);

        builder.Property(email => email.NextAttemptAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(email => email.LockedUntil)
            .HasColumnType("timestamp with time zone");

        builder.Property(email => email.LastAttemptAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(email => email.CreatedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(email => email.SentAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(email => email.IsFinal);

        // Claim due Pending rows.
        builder.HasIndex(email => new { email.Status, email.NextAttemptAt });

        // The per-minute cap count and the retention cleanup.
        builder.HasIndex(email => email.LastAttemptAt);

        // Find Sending rows whose claim has expired.
        builder.HasIndex(email => new { email.Status, email.LockedUntil })
            .HasFilter("\"Status\" = 2");
    }
}
