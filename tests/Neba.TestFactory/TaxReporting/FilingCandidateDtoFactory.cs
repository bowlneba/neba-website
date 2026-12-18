using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingCandidateDtoFactory
{
    public const decimal ValidPay = 0m;

    public const string ValidBowlerId = "01000000000000000000000001";
    public const string ValidBowlerName = "Smith, Pat";

    public static CandidateDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? tournamentPrizeMoney = null,
        decimal? seriesPayouts = null,
        decimal? totalAmount = null,
        decimal? pay = null,
        string? tinStatus = null,
        string? mailingCheck = null,
        string? delivery = null,
        bool? needsReason = null,
        bool? verifyFirst = null,
        IReadOnlyCollection<string>? blockReasons = null)
        => new()
        {
            BowlerId = bowlerId ?? new BowlerId(ValidBowlerId),
            BowlerName = bowlerName ?? ValidBowlerName,
            TournamentPrizeMoney = tournamentPrizeMoney ?? 2_100m,
            SeriesPayouts = seriesPayouts ?? 400m,
            TotalAmount = totalAmount ?? 2_500m,
            Pay = pay ?? ValidPay,
            TinStatus = tinStatus ?? "verified",
            MailingCheck = mailingCheck ?? "verified",
            Delivery = delivery ?? "onlineAccess",
            NeedsReason = needsReason ?? false,
            VerifyFirst = verifyFirst ?? false,
            BlockReasons = blockReasons ?? [],
        };

    public static IReadOnlyCollection<CandidateDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerName: faker.Name.LastName() + ", " + faker.Name.FirstName()))];
    }
}