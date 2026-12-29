using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Uploads;

namespace Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;

internal sealed class UploadTournamentArtifactFileRequestValidator
    : Validator<UploadTournamentArtifactFileRequest>
{
    public UploadTournamentArtifactFileRequestValidator()
    {
        RuleFor(request => request.File)
            .NotNull()
            .WithErrorCode("UploadTournamentArtifactFile.FileRequired")
            .WithMessage("File is required.");

        RuleFor(request => request.File.ContentType)
            .Must(contentType => FileUploadValidationRules.HasAllowedContentType(contentType, TournamentArtifactFiles.AllowedContentTypes))
            .WithErrorCode(FileUploadErrors.InvalidContentType.Code)
            .WithMessage("The file must be a PDF, Word or Excel document, or a JPEG, PNG, WebP or GIF image.")
            .When(request => request.File is not null);

        RuleFor(request => request.File.Length)
            .Must(length => FileUploadValidationRules.IsWithinSizeLimit(length, TournamentArtifactLimits.MaxFileBytes))
            .WithErrorCode(FileUploadErrors.FileSizeExceedsLimit.Code)
            .WithMessage($"The file must not exceed {TournamentArtifactLimits.MaxFileBytes / (1024 * 1024)} MB.")
            .When(request => request.File is not null);
    }
}
