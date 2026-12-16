using System.Data;
using System.Diagnostics.CodeAnalysis;

using Dapper;

using ErrorOr;

using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Bowlers;

internal static class UpdateBowler
{
    extension(Bowler bowler)
    {
        /// <summary>
        /// Applies a Software row: name, gender, birth date, USBC ID, then contact details and the deceased mark.
        /// Changes only what differs. On a name error nothing is applied; see <c>ApplyLegacyDeceasedMark</c>.
        /// A legal name the website owns is kept, and how the row differs is recorded on <paramref name="profile"/>.
        /// </summary>
        public ErrorOr<LegacyContactResult> ApplyLegacyUpdate(
            LegacyBowlerRow row, BowlerTaxProfile? profile, DateTimeOffset now, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(row);
            ArgumentNullException.ThrowIfNull(logger);

            var suffix = LegacyBowlerMapping.MapSuffix(row.Suffix);
            if (suffix is null && !string.IsNullOrWhiteSpace(row.Suffix))
            {
                logger.LogLegacySuffixUnmapped(row.Id, row.Suffix);
            }

            var (firstName, nickname) = row.FirstName.ExtractQuotedNickname();

            // The Software has no nickname field, so a name without quotes says nothing about the nickname.
            nickname ??= bowler.Name.Nickname;

            // An owned legal name is never rebuilt from the row, so a blank Software name cannot fail it.
            ErrorOr<Name> name = profile?.HoldsName == true
                ? bowler.Name with { Nickname = nickname }
                : Name.Create(firstName, row.LastName, row.MiddleInitial, suffix, nickname);
            if (name.IsError)
            {
                return name.Errors;
            }

            var gender = LegacyBowlerMapping.MapGender(row.Gender);

            // A blank Software value is not a removal: keep the ID the website already has.
            var usbcId = LegacyBowlerMapping.MapUsbcId(row.UsbcId) ?? bowler.UsbcId;

            // Past age-based races read a deceased bowler's birth date, so a blank one never clears it. The row's own
            // mark counts: the update that brings the mark can also bring the Software's erased birth date.
            var dateOfBirth = LegacyBowlerMapping.MapDateOfBirth(row.DateOfBirth);
            if (dateOfBirth is null && (bowler.IsDeceased || row.Deceased))
            {
                dateOfBirth = bowler.DateOfBirth;
            }

            var changed = false;

            // Name is owned: assigning an equal new instance would still write, so assign only on a change.
            if (bowler.Name != name.Value)
            {
                bowler.Name = name.Value;
                changed = true;
            }

            if (bowler.Gender != gender)
            {
                bowler.Gender = gender;
                changed = true;
            }

            if (bowler.DateOfBirth != dateOfBirth)
            {
                bowler.DateOfBirth = dateOfBirth;
                changed = true;
            }

            if (!string.Equals(bowler.UsbcId, usbcId, StringComparison.Ordinal))
            {
                bowler.UsbcId = usbcId;
                changed = true;
            }

            var differencesChanged = profile?.CompareNameWithSoftware(bowler.Name, row, now) == true;
            var contact = LegacyBowlerMapping.ApplyContact(bowler, row);
            LegacyBowlerMapping.LogContactProblems(logger, row.Id, contact.Problems);

            // A difference counts as a change, so the save also moves the bowler's row version.
            return contact with { Changed = changed || differencesChanged || contact.Changed };
        }

        /// <summary>
        /// For a row whose name is rejected: applies only the deceased mark, and the region a marked bowler with no
        /// address gets, so bad name text never leaves a deceased bowler in pickers. True when something changed.
        /// </summary>
        public bool ApplyLegacyDeceasedMark(LegacyBowlerRow row)
        {
            ArgumentNullException.ThrowIfNull(row);

            return (row.Deceased || bowler.IsDeceased) && LegacyBowlerMapping.ApplyContact(bowler, row).Changed;
        }
    }

    extension(AppDbContext db)
    {
        /// <summary>
        /// For a row the database rejects: discards the rejected changes, then saves only the deceased mark, so a bad
        /// value elsewhere on the row never leaves a deceased bowler in pickers.
        /// </summary>
        public async Task SaveLegacyDeceasedMarkAloneAsync(LegacyBowlerRow row, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(row);

            db.ChangeTracker.Clear();

            var bowler = await db.Set<Bowler>().SingleOrDefaultAsync(bowler => bowler.LegacyId == row.Id, ct);

            if (bowler?.ApplyLegacyDeceasedMark(row) == true)
            {
                await db.SaveChangesAsync(ct);
            }
        }
    }
}

internal static class UpdateBowlerEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapUpdateBowler()
        {
            app.MapPost("/bowlers/update", (
                UpdateBowlerRequest request,
                [FromServices] IValidator<UpdateBowlerRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<UpdateBowlerSyncJob>(job => job.SyncAsync(request.BowlerId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record UpdateBowlerRequest(int BowlerId);

internal sealed class UpdateBowlerRequestValidator
    : AbstractValidator<UpdateBowlerRequest>
{
    public UpdateBowlerRequestValidator()
    {
        RuleFor(request => request.BowlerId)
            .GreaterThan(0);
    }
}

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class UpdateBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<UpdateBowlerSyncJob> logger,
    TinProfiles tinProfiles,
    TinDifferenceAlerts differenceAlerts,
    TimeProvider clock)
{
    public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        // Loaded before the row is read: an address send that lands in between moves the row version and fails this
        // save, instead of letting a row read before the send undo it.
        var existing = await db.Set<Bowler>().SingleOrDefaultAsync(bowler => bowler.LegacyId == legacyBowlerId, ct);

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerRow>(
            $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new
            {
                Id = legacyBowlerId
            });
#pragma warning restore DAP005

        if (row is null)
        {
            logger.LogLegacyBowlerNotFoundForUpdate(legacyBowlerId);

            return;
        }

        if (existing is null)
        {
            // Decided: fall back to create rather than skip. A missing record here means either the
            // NewBowler call for this legacy id never landed, or this Update event arrived before it -
            // either way, the website should end up with a bowler record either way, not silently drop
            // the update because create-and-update happened to race.
            logger.LogLegacyBowlerNotSyncedYetForUpdate(legacyBowlerId);

            var created = LegacyBowlerMapping.CreateBowler(row, logger);

            if (created.IsError)
            {
                logger.LogLegacyBowlerUpdateFailed(legacyBowlerId, string.Join("; ", created.Errors.Select(e => e.Description)));
                return;
            }

            await NotifyContactProblemsAsync(legacyBowlerId, created.Value.ContactProblems, ct);

            await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
            await db.SaveChangesAsync(ct);

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
            QueueSsnSync(legacyBowlerId);

            return;
        }

        // The bowler is always loaded before the profile.
        var profile = await db.FindTaxProfileAsync(existing.Id, ct);
        var applied = existing.ApplyLegacyUpdate(row, profile, clock.GetUtcNow(), logger);

        if (applied.IsError)
        {
            logger.LogLegacyBowlerUpdateFailed(legacyBowlerId, string.Join("; ", applied.Errors.Select(error => error.Description)));

            if (existing.ApplyLegacyDeceasedMark(row))
            {
                await db.SaveChangesAsync(ct);
            }

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
            QueueSsnSync(legacyBowlerId);

            return;
        }

        await NotifyContactProblemsAsync(legacyBowlerId, applied.Value.Problems, ct);

        var reset = profile is not null && await tinProfiles.ResetIfChangedAsync(profile, existing.Name, ct);

        // A save in the Software that touches no synced field: no write or audit event.
        if (applied.Value.Changed || reset)
        {
            await SaveUpdateAsync(existing, row, ct);
        }

        // Cleared even when nothing changed: a retry after a save that never reached this line finds nothing to change.
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

        // Queued even when nothing changed: the Software save may have changed only the SSN.
        QueueSsnSync(legacyBowlerId);

        // Sends what is owed, including anything an earlier failed run left. Last, so a failed post holds back
        // nothing else.
        await differenceAlerts.SendOwedAsync(ct);
    }

    private void QueueSsnSync(int legacyBowlerId)
        => jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));

    private async Task SaveUpdateAsync(Bowler existing, LegacyBowlerRow row, CancellationToken ct)
    {
        // Name is an owned type table-split into the bowlers row. Reassigning it replaces the
        // owned entity's tracked instance, so EF only marks the owned "Name" entry as
        // Added/Deleted - Bowler's own entry stays Unchanged when only the name changes (the
        // common case). Audit.EntityFramework's opt-in Include<T>() list then audits the Name
        // change in isolation, with no LegacyId/WebsiteId/Id to tie it back to a bowler. Forcing
        // Bowler's own entry to Modified puts it in the same audit event's Entries array.
        db.Entry(existing).State = EntityState.Modified;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            await db.SaveLegacyDeceasedMarkAloneAsync(row, ct);
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            // The rest of the row is still unsaved, so the job must fail and retry.
            throw;
        }
    }

    // Alert before saving. If the post fails, the retry still has everything to report; once saved, a stand-in's
    // new text is stored and a retry would report nothing.
    private Task NotifyContactProblemsAsync(int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems, CancellationToken ct)
        => problems.Count == 0
            ? Task.CompletedTask
            : manualInterventionNotifier.NotifyAsync(LegacyContactAlerts.Create(legacyBowlerId, problems), ct);
}

internal static partial class UpdateBowlerSyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No bowler found in neba-fwk for legacy id {LegacyBowlerId}; skipping update sync.")]
    public static partial void LogLegacyBowlerNotFoundForUpdate(this ILogger<UpdateBowlerSyncJob> logger, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Legacy bowler {LegacyBowlerId} has no existing website record; creating instead of updating.")]
    public static partial void LogLegacyBowlerNotSyncedYetForUpdate(this ILogger<UpdateBowlerSyncJob> logger, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to apply legacy update for bowler {LegacyBowlerId}: {Errors}.")]
    public static partial void LogLegacyBowlerUpdateFailed(this ILogger<UpdateBowlerSyncJob> logger, int legacyBowlerId, string errors);
}