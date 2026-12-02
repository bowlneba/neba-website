using System.Data;

using Dapper;

using ErrorOr;

using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Bowlers;

internal static class UpdateBowler
{
    extension(Bowler bowler)
    {
        public void ApplyLegacyUpdate(
            Name name,
            Gender? gender = null,
            DateOnly? dateOfBirth = null,
            string? usbcId = null)
        {
            bowler.Name = name;
            bowler.Gender = gender;
            bowler.DateOfBirth = dateOfBirth;
            // A blank Software value is not a removal: keep the ID the website already has.
            bowler.UsbcId = usbcId ?? bowler.UsbcId;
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

internal sealed class UpdateBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<UpdateBowlerSyncJob> logger)
{
    public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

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

        var existing = await db.Set<Bowler>().SingleOrDefaultAsync(bowler => bowler.LegacyId == legacyBowlerId, ct);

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

            await cache.RemoveByTagAsync("neba:bowlers", token: ct);

            return;
        }

        var gender = LegacyBowlerMapping.MapGender(row.Gender);
        var dateOfBirth = LegacyBowlerMapping.MapDateOfBirth(row.DateOfBirth);

        var suffix = LegacyBowlerMapping.MapSuffix(row.Suffix);
        if (suffix is null && !string.IsNullOrWhiteSpace(row.Suffix))
        {
            logger.LogLegacySuffixUnmappedForUpdate(legacyBowlerId, row.Suffix);
        }

        var (firstName, nickname) = row.FirstName.ExtractQuotedNickname();

        var name = Name.Create(firstName, row.LastName, row.MiddleInitial, suffix, nickname);

        if (name.IsError)
        {
            logger.LogLegacyBowlerUpdateFailed(legacyBowlerId, string.Join("; ", name.Errors.Select(error => error.Description)));

            return;
        }

        existing.ApplyLegacyUpdate(name.Value, gender, dateOfBirth, LegacyBowlerMapping.MapUsbcId(row.UsbcId));

        // Name is an owned type table-split into the bowlers row. Reassigning it replaces the
        // owned entity's tracked instance, so EF only marks the owned "Name" entry as
        // Added/Deleted - Bowler's own entry stays Unchanged when only the name changes (the
        // common case). Audit.EntityFramework's opt-in Include<T>() list then audits the Name
        // change in isolation, with no LegacyId/WebsiteId/Id to tie it back to a bowler. Forcing
        // Bowler's own entry to Modified puts it in the same audit event's Entries array.
        db.Entry(existing).State = EntityState.Modified;

        await db.SaveChangesAsync(ct);

        await cache.RemoveByTagAsync("neba:bowlers", token: ct);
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
        Level = LogLevel.Warning,
        Message = "Could not map legacy suffix '{LegacySuffix}' (bowler {LegacyBowlerId}) to a known NameSuffix; leaving suffix blank.")]
    public static partial void LogLegacySuffixUnmappedForUpdate(this ILogger logger, int legacyBowlerId, string legacySuffix);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to apply legacy update for bowler {LegacyBowlerId}: {Errors}.")]
    public static partial void LogLegacyBowlerUpdateFailed(this ILogger<UpdateBowlerSyncJob> logger, int legacyBowlerId, string errors);
}