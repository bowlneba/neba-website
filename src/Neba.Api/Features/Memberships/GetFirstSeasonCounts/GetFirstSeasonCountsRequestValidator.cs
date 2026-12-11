using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed class GetFirstSeasonCountsRequestValidator
    : Validator<GetFirstSeasonCountsRequest>
{
    public GetFirstSeasonCountsRequestValidator()
    {
        RuleFor(r => r.Year).IsMembershipYear("GetFirstSeasonCountsRequest");
    }
}
