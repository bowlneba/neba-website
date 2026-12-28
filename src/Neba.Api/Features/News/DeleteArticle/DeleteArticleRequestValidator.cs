using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.News.DeleteArticle;

internal sealed class DeleteArticleRequestValidator
    : Validator<DeleteArticleRequest>
{
    public DeleteArticleRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty()
            .WithErrorCode("DeleteArticleRequest.IdRequired")
            .WithMessage("Id is required.")
            .MustParseAsUlid()
            .WithErrorCode("DeleteArticleRequest.IdInvalidLength")
            .WithMessage("Id must be a 26-character ULID.");
    }
}