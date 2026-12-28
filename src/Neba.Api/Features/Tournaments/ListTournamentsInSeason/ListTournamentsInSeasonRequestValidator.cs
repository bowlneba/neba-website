using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.ListTournamentsInSeason;

internal sealed class ListTournamentsInSeasonRequestValidator
    : Validator<ListTournamentsInSeasonRequest>
{
    public ListTournamentsInSeasonRequestValidator()
    {
        RuleFor(r => r.SeasonId)
            .NotEmpty()
            .WithErrorCode("ListTournamentsInSeasonRequest.SeasonIdRequired")
            .WithMessage("Season ID is required.")
            .MustParseAsUlid()
            .WithErrorCode("ListTournamentsInSeasonRequest.SeasonIdInvalidLength")
            .WithMessage("Season ID must be a 26-character ULID.");
    }
}