using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewQueryHandler(
    AppDbContext db,
    FilingCandidateReader reader,
    FormReadinessReader readiness,
    IInformationReturnFiler filer,
    TimeProvider clock)
    : IQueryHandler<GetFilingReviewQuery, FilingReviewDto>
{
    public async Task<FilingReviewDto> HandleAsync(GetFilingReviewQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var isReady = await readiness.IsReadyAsync(query.Form, query.TaxYear, cancellationToken);
        var rows = await reader.ReadAsync(query.Form, query.TaxYear, cancellationToken);
        var latestFiling = await db.FindLatestFilingAsync(new TaxFilingKey(query.Form, query.TaxYear), cancellationToken);

        var ordered = rows
            .OrderByDescending(row => row.Candidate.Earnings.Total)
            .ThenBy(row => row.BowlerName.ToListName(), StringComparer.OrdinalIgnoreCase)
            .ToList();

        var open = ordered
            .Where(row => row.Candidate is { IsAtOrOverThreshold: true, IsLeftOut: false }
                && FilingCandidateRules.IsOpenToPrepare(row.Latest))
            .Select(row => ToCandidate(row, query.TaxYear, now))
            .ToList();

        return new FilingReviewDto
        {
            IsReady = isReady,
            IsPrepareOpen = TaxFilingCalendar.CanPrepare(query.TaxYear, now, filer.FilesRealReturns),
            Candidates = [.. open.Where(candidate => candidate.BlockReasons.Count == 0)],
            Blocked = [.. open.Where(candidate => candidate.BlockReasons.Count > 0)],
            LeftOut = [.. ordered
                .Where(row => row.Candidate is { IsAtOrOverThreshold: true, IsLeftOut: true })
                .Select(row => new LeftOutDto(
                    row.Candidate.BowlerId,
                    row.BowlerName.ToListName(),
                    row.Candidate.Earnings.Total,
                    [.. row.LeftOutReasons.Select(reason => reason.Name)]))],
            Returns = [.. ordered
                .Where(row => row.Latest is not null && row.Latest.Status != TaxReturnStatus.Discarded)
                .Select(row => ToReturn(row, row.Latest!, now))],
            LatestFiling = latestFiling is null
                ? null
                : new LatestFilingDto(
                    latestFiling.Id, latestFiling.Kind.Name, latestFiling.State.Name, latestFiling.FailureCode?.Name),
        };
    }

    private static CandidateDto ToCandidate(FilingCandidateRow row, int taxYear, DateTimeOffset now)
    {
        var candidate = row.Candidate;
        var delivery = DeliveryMethod.For(candidate.Email is not null, taxYear, now);

        return new CandidateDto
        {
            BowlerId = candidate.BowlerId,
            BowlerName = row.BowlerName.ToListName(),
            TournamentPrizeMoney = candidate.Earnings.TournamentPrizeMoney,
            SeriesPayouts = candidate.Earnings.SeriesPayouts,
            Pay = candidate.Earnings.Pay,
            TotalAmount = candidate.Earnings.Total,
            // A changed pair is no longer what was verified.
            TinStatus = candidate.TinPairChanged ? Domain.TinStatus.Unverified.Name : candidate.TinStatus.Name,
            MailingCheck = candidate switch
            {
                { Address: null } => MailingCheckValues.Missing,
                { Address.Coordinates: not null } => MailingCheckValues.Verified,
                { AddressCannotBeVerified: true } => MailingCheckValues.CannotBeVerified,
                _ => MailingCheckValues.Unverified,
            },
            Delivery = delivery.Name,
            NeedsReason = FilingCandidateRules.NeedsAddressReason(candidate),
            VerifyFirst = FilingCandidateRules.AsksToVerifyFirst(candidate, delivery),
            BlockReasons = [.. FilingCandidateRules.BlockReasons(candidate).Select(reason => reason.Name)],
        };
    }

    private static ReturnDto ToReturn(FilingCandidateRow row, TaxReturn latest, DateTimeOffset now)
    {
        var staleReasons = latest.Status == TaxReturnStatus.Prepared
            ? FilingCandidateRules.StaleReasons(latest, row.Candidate)
            : [];
        var amountDiffers = latest.NeedsCorrection || staleReasons.Contains(StaleDraftReason.Amount);
        var earnings = row.Candidate.Earnings;

        return new()
        {
            Id = latest.Id,
            BowlerId = latest.BowlerId,
            BowlerName = row.BowlerName.ToListName(),
            Status = latest.Status.Name,
            TotalAmount = latest.Amounts.Total,
            Pay = latest.Amounts.Pay,
            Delivery = latest.DeliveryMethod.Name,
            OnlineAccessStatus = latest.OnlineAccessStatus?.Name,
            ConsentStatus = latest.ConsentStatus?.Name,
            MailedCopyStatus = latest.MailingStatus?.Name,
            MailOrderedAtUtc = latest.MailOrderedAtUtc,
            IsOutOfDate = staleReasons.Count > 0,
            OutOfDateReasons = [.. staleReasons.Select(reason => reason.Name)],
            CurrentTotalAmount = amountDiffers ? earnings.Total : null,
            CurrentTournamentPrizeMoney = amountDiffers ? earnings.TournamentPrizeMoney : null,
            CurrentSeriesPayouts = amountDiffers ? earnings.SeriesPayouts : null,
            CurrentPay = amountDiffers ? earnings.Pay : null,
            MailRequestedAtUtc = latest.MailRequestedAtUtc,
            NeedsCorrection = latest.NeedsCorrection,
            CanDiscard = latest.CanDiscard,
            CanOrderMail = latest.CanOrderMail(now),
            ErrorCode = latest.ErrorCode,
            ErrorField = latest.ErrorField,
        };
    }
}