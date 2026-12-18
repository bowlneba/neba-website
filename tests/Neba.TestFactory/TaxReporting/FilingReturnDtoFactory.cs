using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingReturnDtoFactory
{
    public const decimal ValidPay = 0m;

    public const string ValidReturnId = "01000000000000000000000003";

    public static ReturnDto Create(
        TaxReturnId? id = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? status = null,
        decimal? totalAmount = null,
        decimal? pay = null,
        string? delivery = null,
        string? onlineAccessStatus = null,
        bool? isOutOfDate = null,
        IReadOnlyCollection<string>? outOfDateReasons = null,
        bool? needsCorrection = null,
        bool? canDiscard = null,
        bool? canOrderMail = null,
        decimal? currentPay = null)
        => new()
        {
            Id = id ?? new TaxReturnId(ValidReturnId),
            BowlerId = bowlerId ?? new BowlerId(FilingCandidateDtoFactory.ValidBowlerId),
            BowlerName = bowlerName ?? FilingCandidateDtoFactory.ValidBowlerName,
            Status = status ?? "filed",
            TotalAmount = totalAmount ?? 2_500m,
            Pay = pay ?? ValidPay,
            Delivery = delivery ?? "onlineAccess",
            OnlineAccessStatus = onlineAccessStatus ?? "emailSent",
            IsOutOfDate = isOutOfDate ?? false,
            OutOfDateReasons = outOfDateReasons ?? [],
            NeedsCorrection = needsCorrection ?? false,
            CanDiscard = canDiscard ?? false,
            CanOrderMail = canOrderMail ?? true,
            CurrentPay = currentPay,
        };

    public static IReadOnlyCollection<ReturnDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerName: faker.Name.LastName() + ", " + faker.Name.FirstName()))];
    }
}