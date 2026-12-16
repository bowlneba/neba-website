using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A candidate with what the page shows beside it. <see cref="Latest"/> is untracked.</summary>
internal sealed record FilingCandidateRow(
    FilingCandidate Candidate,
    Name BowlerName,
    IReadOnlyCollection<LeftOutReason> LeftOutReasons,
    TaxReturn? Latest)
{
    public override string ToString() => Candidate.BowlerId.ToString();
}
