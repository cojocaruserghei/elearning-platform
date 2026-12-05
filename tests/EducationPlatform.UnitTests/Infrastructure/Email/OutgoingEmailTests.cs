using EducationPlatform.Infrastructure.Email;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class OutgoingEmailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private const string Model = """{"recipientName":"Ana"}""";

    [Fact]
    public void Create_ValidInput_StartsPendingAndDueNow()
    {
        var email = OutgoingEmail.Create("TestEmail", "  ana@example.com ", " Ana ", "ro", Model, "https://example.com/u", Now);

        Assert.NotEqual(Guid.Empty, email.Id);
        Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
        Assert.Equal("ana@example.com", email.ToAddress);
        Assert.Equal("Ana", email.ToName);
        Assert.Equal("ro", email.Language);
        Assert.Equal(Model, email.ModelJson);
        Assert.Equal("https://example.com/u", email.UnsubscribeUrl);
        Assert.Equal(0, email.Attempts);
        Assert.Equal(Now, email.CreatedAt);
        Assert.Equal(Now, email.NextAttemptAt);
        Assert.Null(email.LockedUntil);
        Assert.Null(email.LastAttemptAt);
        Assert.Null(email.SentAt);
    }

    public static TheoryData<string, string, string?, string, string, string?> InvalidInputs => new()
    {
        { "", "a@example.com", null, "en", Model, null },
        { new string('t', 101), "a@example.com", null, "en", Model, null },
        { "TestEmail", " ", null, "en", Model, null },
        { "TestEmail", new string('a', 251) + "@x.com", null, "en", Model, null },
        { "TestEmail", "a@example.com", new string('n', 201), "en", Model, null },
        { "TestEmail", "a@example.com", null, "de", Model, null },
        { "TestEmail", "a@example.com", null, "EN", Model, null },
        { "TestEmail", "a@example.com", null, "en", " ", null },
        { "TestEmail", "a@example.com", null, "en", Model, "/relative" },
        { "TestEmail", "a@example.com", null, "en", Model, "https://example.com/" + new string('u', 2048) }
    };

    [Theory]
    [MemberData(nameof(InvalidInputs))]
    public void Create_InvalidInput_Throws(
        string template, string to, string? toName, string language, string modelJson, string? unsubscribeUrl)
    {
        Assert.Throws<ArgumentException>(() =>
            OutgoingEmail.Create(template, to, toName, language, modelJson, unsubscribeUrl, Now));
    }

    [Fact]
    public void MarkSent_ClaimedEmail_IsSentAndModelCleared()
    {
        var email = Claimed();

        email.MarkSent(Now.AddMinutes(1));

        Assert.Equal(OutgoingEmailStatus.Sent, email.Status);
        Assert.Equal(1, email.Attempts);
        Assert.Equal(Now.AddMinutes(1), email.SentAt);
        Assert.Equal(Now.AddMinutes(1), email.LastAttemptAt);
        Assert.Null(email.LockedUntil);
        Assert.Null(email.ModelJson);
    }

    [Fact]
    public void MarkFailed_ClaimedEmail_IsFailedAndModelCleared()
    {
        var email = Claimed();

        email.MarkFailed("SmtpCommandException 550 RecipientNotAccepted", Now);

        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.Equal(1, email.Attempts);
        Assert.Equal("SmtpCommandException 550 RecipientNotAccepted", email.LastError);
        Assert.Null(email.ModelJson);
        Assert.Null(email.SentAt);
    }

    [Fact]
    public void MarkFailed_LongError_IsTruncated()
    {
        var email = Claimed();

        email.MarkFailed(new string('e', 600), Now);

        Assert.Equal(OutgoingEmail.LastErrorMaxLength, email.LastError!.Length);
    }

    [Fact]
    public void ScheduleRetry_ClaimedEmail_IsPendingAgainAndKeepsModel()
    {
        var email = Claimed();

        email.ScheduleRetry("IOException", Now.AddMinutes(1), Now);

        Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
        Assert.Equal(1, email.Attempts);
        Assert.Equal(Now.AddMinutes(1), email.NextAttemptAt);
        Assert.Equal(Now, email.LastAttemptAt);
        Assert.Equal("IOException", email.LastError);
        Assert.Equal(Model, email.ModelJson);
        Assert.Null(email.LockedUntil);
    }

    [Fact]
    public void MarkInterrupted_ClaimedEmail_IsFailedWithoutAnotherAttempt()
    {
        var email = Claimed();

        email.MarkInterrupted(Now);

        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.Equal(0, email.Attempts);
        Assert.Equal(OutgoingEmail.InterruptedError, email.LastError);
        Assert.Null(email.ModelJson);
    }

    [Fact]
    public void Changes_PendingEmail_AreRefused()
    {
        var email = OutgoingEmail.Create("TestEmail", "a@example.com", null, "en", Model, null, Now);

        Assert.Throws<InvalidOperationException>(() => email.MarkSent(Now));
        Assert.Throws<InvalidOperationException>(() => email.MarkFailed("x", Now));
        Assert.Throws<InvalidOperationException>(() => email.ScheduleRetry("x", Now, Now));
        Assert.Throws<InvalidOperationException>(() => email.MarkInterrupted(Now));
    }

    [Theory]
    [InlineData(OutgoingEmailStatus.Sent)]
    [InlineData(OutgoingEmailStatus.Failed)]
    public void Changes_FinalEmail_AreRefused(OutgoingEmailStatus final)
    {
        var email = Claimed();
        if (final == OutgoingEmailStatus.Sent)
        {
            email.MarkSent(Now);
        }
        else
        {
            email.MarkFailed("x", Now);
        }

        Assert.True(email.IsFinal);
        Assert.Throws<InvalidOperationException>(() => email.Claim(Now));
        Assert.Throws<InvalidOperationException>(() => email.MarkSent(Now));
        Assert.Throws<InvalidOperationException>(() => email.MarkFailed("x", Now));
        Assert.Throws<InvalidOperationException>(() => email.ScheduleRetry("x", Now, Now));
        Assert.Throws<InvalidOperationException>(() => email.MarkInterrupted(Now));
    }

    private static OutgoingEmail Claimed()
    {
        var email = OutgoingEmail.Create("TestEmail", "a@example.com", null, "en", Model, null, Now);
        email.Claim(Now.AddMinutes(5));
        return email;
    }
}
