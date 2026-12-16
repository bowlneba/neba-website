using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxReturnFactory
{
    public const string ValidSubmissionId = "submission-1";
    public static readonly DateTimeOffset ValidAt = TaxFilingFactory.ValidAt;

    public static TaxReturn Create(
        TaxFiling? prepare = null,
        BowlerId? bowlerId = null,
        TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null,
        string? addressOverrideReason = null,
        DateTimeOffset? at = null)
        => TaxReturn.Create(
            prepare ?? TaxFilingFactory.Create(),
            bowlerId ?? BowlerId.New(),
            draft ?? TaxReturnDraftInputFactory.Create(),
            delivery ?? DeliveryMethod.PostalOnly,
            addressIsVerified: addressOverrideReason is null,
            addressOverrideReason,
            at ?? ValidAt).Value;

    public static TaxReturn CreatePrepared(
        TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, string? submissionId = null, string? recordId = null, DateTimeOffset? at = null)
    {
        var row = Create(prepare, bowlerId, draft, delivery, at: at);
        row.RecordCreated(submissionId ?? ValidSubmissionId, recordId ?? $"record-{row.Id}", at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateFiling(
        TaxFiling file, TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, DateTimeOffset? at = null)
    {
        var row = CreatePrepared(prepare, bowlerId, draft, delivery, at: at);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateFiled(
        TaxFiling? file = null, TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, DateTimeOffset? at = null)
    {
        var row = CreateFiling(
            file ?? TaxFilingFactory.Create(kind: TaxFilingKind.File), prepare, bowlerId, draft, delivery, at);
        row.MarkFiled(at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateAccepted(TaxFiling? file = null, TaxFiling? prepare = null, DeliveryMethod? delivery = null)
    {
        var row = CreateFiled(file, prepare, delivery: delivery);
        row.Accept(ValidAt);

        return row;
    }

    public static TaxReturn CreateRejected(TaxFiling? file = null, TaxFiling? prepare = null)
    {
        var row = CreateFiled(file, prepare);
        row.Reject("F00-000001", "TIN", ValidAt);

        return row;
    }

    public static TaxReturn CreateError(
        TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null)
    {
        var row = Create(prepare, bowlerId, draft);
        row.RefuseCreate("F00-000001", "TIN", ValidAt);

        return row;
    }

    public static IReadOnlyCollection<TaxReturn> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);
        var prepare = TaxFilingFactory.Create(returnCount: count);

        return [.. TaxReturnDraftInputFactory.Bogus(count, seed)
            .Select(draft => CreatePrepared(prepare, new BowlerId(Ulid.BogusString(faker)), draft))];
    }
}
