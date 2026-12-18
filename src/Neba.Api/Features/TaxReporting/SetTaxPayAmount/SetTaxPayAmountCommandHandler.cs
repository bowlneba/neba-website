using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed class SetTaxPayAmountCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader, TaxPayLock payLock,
    IBackgroundJobScheduler scheduler, TimeProvider clock, ILogger<SetTaxPayAmountCommandHandler> logger)
    : ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto>
{
    public async Task<ErrorOr<SavedTaxPayAmountDto>> HandleAsync(SetTaxPayAmountCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        // Held to the end of the save, so no other pay write of the year runs between the reads and it.
        using var held = await payLock.AcquireAsync(command.Year, cancellationToken);
        if (held is null) { return TaxPayErrors.AmountConcurrentChange; }

        var isDeceased = await db.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == command.BowlerId)
            .Select(bowler => (bool?)bowler.IsDeceased)
            .SingleOrDefaultAsync(cancellationToken);
        if (isDeceased is null) { return TaxReportingErrors.BowlerNotFound(command.BowlerId); }

        var existing = await db.TaxPayAmounts
            .SingleOrDefaultAsync(row => row.TaxYear == command.Year && row.BowlerId == command.BowlerId, cancellationToken);

        if (VersionRefusal(existing, command.ExpectedVersion) is { } refusal) { return refusal; }

        var total = TaxPayCountRules.Total(await counts.ReadAsync(command.Year, cancellationToken));
        var now = clock.GetUtcNow();

        var applied = Apply(existing, command, actor, total, now, isDeceased.Value);
        if (applied.IsError) { return applied.Errors; }
        var (row, old, valueChanged) = applied.Value;

        db.TaxPayAmountChanges.Add(row.RecordChange(old));

        var reopened = valueChanged && await db.ReopenPayYearAsync(command.Year, cancellationToken);

        var saved = await db.SavePayOrConflictAsync(TaxPayErrors.AmountConcurrentChange, cancellationToken);
        if (saved.IsError) { return saved.Errors; }

        if (valueChanged) { await PayAlerts.EnqueueFiledCheckAsync(reader, scheduler, command.Year, command.BowlerId, cancellationToken); }

        logger.LogTaxPayAmountSet(command.BowlerId, command.Year, valueChanged, reopened);

        return new SavedTaxPayAmountDto(row.Amount, row.EntryCountWhenSet, row.EnteredByName, row.EnteredAtUtc, row.Version, reopened);
    }

    private static Error? VersionRefusal(TaxPayAmount? existing, uint? expectedVersion)
    {
        if (existing is null)
        {
            return expectedVersion is null ? null : TaxPayErrors.AmountConcurrentChange;
        }

        if (expectedVersion is null) { return TaxPayErrors.AmountAlreadyExists; }

        return existing.Version == expectedVersion ? null : TaxPayErrors.AmountConcurrentChange;
    }

    // Adds or changes the row. Old is null for an add, which always counts as a changed value.
    private ErrorOr<(TaxPayAmount Row, decimal? Old, bool ValueChanged)> Apply(
        TaxPayAmount? existing, SetTaxPayAmountCommand command, FilingActor actor, int total, DateTimeOffset now,
        bool isDeceased)
    {
        if (existing is null)
        {
            var created = TaxPayAmount.Create(
                command.BowlerId, command.Year, command.Amount, actor, total, now, isDeceased);
            if (created.IsError) { return created.Errors; }
            db.TaxPayAmounts.Add(created.Value);

            return (created.Value, null, true);
        }

        db.Entry(existing).Property(r => r.Version).OriginalValue = command.ExpectedVersion!.Value;
        var old = existing.Amount;
        var changed = existing.ChangeAmount(command.Amount, actor, total, now);
        if (changed.IsError) { return changed.Errors; }

        return (existing, old, changed.Value);
    }
}

internal static partial class SetTaxPayAmountLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Bowler {BowlerId}: pay of tax year {Year} saved. Value changed: {ValueChanged}, year reopened: {YearReopened}.")]
    public static partial void LogTaxPayAmountSet(
        this ILogger<SetTaxPayAmountCommandHandler> logger, BowlerId bowlerId, int year, bool valueChanged, bool yearReopened);
}