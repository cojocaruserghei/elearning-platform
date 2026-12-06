using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

/// <summary>Never logged: it carries both passwords.</summary>
public sealed record ChangeMyPasswordCommand(string CurrentPassword, string NewPassword) : IRequest<ChangeMyPasswordResult>
{
    public override string ToString() => nameof(ChangeMyPasswordCommand);
}
