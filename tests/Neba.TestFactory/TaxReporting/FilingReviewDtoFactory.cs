using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingReviewDtoFactory
{
    public const string ValidFilingId = "01000000000000000000000004";

    public static FilingReviewDto Create(
        IReadOnlyCollection<CandidateDto>? candidates = null,
        IReadOnlyCollection<CandidateDto>? blocked = null,
        IReadOnlyCollection<LeftOutDto>? leftOut = null,
        IReadOnlyCollection<ReturnDto>? returns = null,
        LatestFilingDto? latestFiling = null)
        => new()
        {
            IsReady = true,
            IsPrepareOpen = true,
            Candidates = candidates ?? [FilingCandidateDtoFactory.Create()],
            Blocked = blocked ?? [FilingCandidateDtoFactory.Create(blockReasons: ["missingSsn"])],
            LeftOut = leftOut ?? [new LeftOutDto(
                new BowlerId("01000000000000000000000002"), "Jones, Lee", 2_500m, ["outsideUnitedStates"])],
            Returns = returns ?? [FilingReturnDtoFactory.Create()],
            LatestFiling = latestFiling ?? new LatestFilingDto(new TaxFilingId(ValidFilingId), "file", "failed", "noCredit"),
        };

    public static IReadOnlyCollection<FilingReviewDto> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            candidates: FilingCandidateDtoFactory.Bogus(2, seed + i)))];
}
