using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewEndpoint(IQueryHandler<GetFilingReviewQuery, FilingReviewDto> queryHandler)
    : Endpoint<GetFilingReviewRequest, FilingReviewResponse>
{
    public override void Configure()
    {
        Get("{year}/forms/{form}/returns");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetFilingReviewRequest>>();

        Description(description => description
            .WithName("GetFilingReview")
            .WithTags("Admin")
            .Produces<FilingReviewResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetFilingReviewRequest req, CancellationToken ct)
    {
        var form = TaxForm.FromName(req.Form);
        var dto = await queryHandler.HandleAsync(new GetFilingReviewQuery(form, req.Year), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new FilingReviewResponse
        {
            TaxYear = req.Year,
            Form = req.Form,
            SendBy = TaxFilingCalendar.SendBy(req.Year),
            IrsDeadline = TaxFilingCalendar.IrsDeadline(form, req.Year),
            AutomaticMailOn = TaxFilingCalendar.AutomaticMailOn(req.Year),
            IsReady = dto.IsReady,
            IsPrepareOpen = dto.IsPrepareOpen,
            Candidates = [.. dto.Candidates.Select(ToResponse)],
            Blocked = [.. dto.Blocked.Select(ToResponse)],
            LeftOut = [.. dto.LeftOut.Select(row => new LeftOutBowlerResponse
            {
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                TotalAmount = row.TotalAmount,
                LeftOutReasons = row.LeftOutReasons,
            })],
            Returns = [.. dto.Returns.Select(row => new FilingReturnResponse
            {
                ReturnId = row.Id.Value.ToString(),
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                Status = row.Status,
                TotalAmount = row.TotalAmount,
                Pay = row.Pay,
                Delivery = row.Delivery,
                OnlineAccessStatus = row.OnlineAccessStatus,
                ConsentStatus = row.ConsentStatus,
                MailedCopyStatus = row.MailedCopyStatus,
                MailOrderedAtUtc = row.MailOrderedAtUtc,
                IsOutOfDate = row.IsOutOfDate,
                OutOfDateReasons = row.OutOfDateReasons,
                CurrentTotalAmount = row.CurrentTotalAmount,
                CurrentTournamentPrizeMoney = row.CurrentTournamentPrizeMoney,
                CurrentSeriesPayouts = row.CurrentSeriesPayouts,
                CurrentPay = row.CurrentPay,
                MailRequestedAtUtc = row.MailRequestedAtUtc,
                NeedsCorrection = row.NeedsCorrection,
                CanDiscard = row.CanDiscard,
                CanOrderMail = row.CanOrderMail,
                ErrorCode = row.ErrorCode,
                ErrorField = row.ErrorField,
            })],
            LatestFiling = dto.LatestFiling is { } latest
                ? new LatestFilingResponse
                {
                    FilingId = latest.Id.Value.ToString(),
                    Kind = latest.Kind,
                    State = latest.State,
                    FailureCode = latest.FailureCode,
                }
                : null,
        }, ct);
    }

    private static FilingCandidateResponse ToResponse(CandidateDto row)
        => new()
        {
            BowlerId = row.BowlerId.Value.ToString(),
            BowlerName = row.BowlerName,
            TournamentPrizeMoney = row.TournamentPrizeMoney,
            SeriesPayouts = row.SeriesPayouts,
            Pay = row.Pay,
            TotalAmount = row.TotalAmount,
            TinStatus = row.TinStatus,
            MailingCheck = row.MailingCheck,
            Delivery = row.Delivery,
            NeedsReason = row.NeedsReason,
            VerifyFirst = row.VerifyFirst,
            BlockReasons = row.BlockReasons,
        };
}