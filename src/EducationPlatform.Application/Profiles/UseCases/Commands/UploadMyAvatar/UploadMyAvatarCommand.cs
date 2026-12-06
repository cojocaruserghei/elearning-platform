using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;

/// <summary>One avatar file. <paramref name="Content"/> must be seekable.</summary>
public sealed record UploadMyAvatarCommand(string FileName, Stream Content, long Length) : IRequest<UploadMyAvatarResult>;
