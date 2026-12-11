using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed class GetMemberCountsRequestValidator
    : Validator<GetMemberCountsRequest>
{
    public GetMemberCountsRequestValidator()
    {
        RuleFor(r => r.Year).IsMembershipYear("GetMemberCountsRequest");

        RuleForEach(r => r.ExcludeType)
            .Must(code => MembershipYearReader.YearlyTypes.Any(type => type.Value == code))
            .WithErrorCode("GetMemberCountsRequest.ExcludeTypeInvalid")
            .WithMessage("Excluded types must be yearly membership types.");
    }
}
