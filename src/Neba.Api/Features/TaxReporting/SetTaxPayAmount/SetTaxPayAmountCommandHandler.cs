using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed class SetTaxPayAmountCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader,
    IBackgroundJobScheduler scheduler, TimeProvider clock, ILogger<SetTaxPayAmountCommandHandler> logger)
    : ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto>
{
    public async Task<ErrorOr<SavedTaxPayAmountDto>> HandleAsync(SetTaxPayAmountCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        var isDeceased = await db.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == command.BowlerId)
            .Select(bowler => (bool?)bowler.IsDeceased)
            .SingleOrDefaultAsync(cancellationToken);
        if (isDeceased is null) { return TaxReportingErrors.BowlerNotFound(command.BowlerId); }

        var existing = await db.TaxPayAmounts
            .SingleOrDefaultAsync(row => row.TaxYear == command.Year && row.BowlerId == command.BowlerId, cancellationToken);

        if (existing is null && command.ExpectedVersion is not null) { return TaxPayErrors.AmountConcurrentChange; }
        if (existing is not null && command.ExpectedVersion is null) { return TaxPayErrors.AmountAlreadyExists; }
        if (existing is not null && existing.Version != command.ExpectedVersion) { return TaxPayErrors.AmountConcurrentChange; }
        // Adding is refused for good; changing a row that already exists is history and stays allowed.
        if (existing is null && isDeceased == true) { return TaxPayErrors.BowlerNotSelectable(command.BowlerId); }

        var total = TaxPayCountRules.Total(await counts.ReadAsync(command.Year, cancellationToken));
        var now = clock.GetUtcNow();
        TaxPayAmount row; decimal? old; bool valueChanged;

        if (existing is null)
        {
            var created = TaxPayAmount.Create(command.BowlerId, command.Year, command.Amount, actor, total, now);
            if (created.IsError) { return created.Errors; }
            row = created.Value; old = null; valueChanged = true;
            db.TaxPayAmounts.Add(row);
        }
        else
        {
            db.Entry(existing).Property(r => r.Version).OriginalValue = command.ExpectedVersion!.Value;
            old = existing.Amount;
            var changed = existing.ChangeAmount(command.Amount, actor, total, now);
            if (changed.IsError) { return changed.Errors; }
            row = existing; valueChanged = changed.Value;
        }

        db.TaxPayAmountChanges.Add(row.RecordChange(old));

        var reopened = false;
        if (valueChanged)
        {
            var completed = await db.TaxPayYears.SingleOrDefaultAsync(y => y.TaxYear == command.Year, cancellationToken);
            if (completed is not null) { db.TaxPayYears.Remove(completed); reopened = true; }
        }

        var saved = await db.SavePayOrConflictAsync(TaxPayErrors.AmountConcurrentChange, cancellationToken);
        if (saved.IsError) { return saved.Errors; }

        if (valueChanged) { await PayAlerts.EnqueueFiledCheckAsync(reader, scheduler, command.Year, command.BowlerId, cancellationToken); }

        logger.LogTaxPayAmountSet(command.BowlerId, command.Year, valueChanged, reopened);

        return new SavedTaxPayAmountDto(row.Amount, row.EntryCountWhenSet, row.EnteredByName, row.EnteredAtUtc, row.Version, reopened);
    }
}

internal static partial class SetTaxPayAmountLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Bowler {BowlerId}: pay of tax year {Year} saved. Value changed: {ValueChanged}, year reopened: {YearReopened}.")]
    public static partial void LogTaxPayAmountSet(
        this ILogger<SetTaxPayAmountCommandHandler> logger, BowlerId bowlerId, int year, bool valueChanged, bool yearReopened);
}
