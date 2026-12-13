using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Tells staff which bowlers the Software now differs from. Names the bowler's id and the fields, never a value.
/// </summary>
internal sealed class TinDifferenceAlerts(
    AppDbContext db, IKeyedLockProvider locks, IManualInterventionNotifier notifier, TimeProvider clock)
{
    // Ten bowlers fit one Discord field, so no line is cut and then stamped as sent.
    private const int BowlersPerAlert = 10;

    /// <summary>Call after saving. Sends what is owed, then stamps it, so a failed post is retried.</summary>
    public async Task SendOwedAsync(CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync("tin-difference-alerts", TimeSpan.FromSeconds(10), ct);

        if (held is null)
        {
            return;
        }

        var owed = await db.Set<BowlerTaxDifference>()
            .Where(difference => difference.AlertedAtUtc == null)
            .ToListAsync(ct);

        foreach (var batch in owed.GroupBy(difference => difference.BowlerId).Chunk(BowlersPerAlert))
        {
            var lines = batch.Select(group =>
                $"{group.Key}: {string.Join(", ", group.Select(difference => difference.Field.Name).Order(StringComparer.Ordinal))}");

            await notifier.NotifyAsync(
                new DiscordAlert(
                    DiscordAlertSeverity.Warning,
                    "Software values differ from verified records",
                    "The sync kept the website's values. Fix the Software, or return the bowler to it.",
                    new Dictionary<string, string> { ["Bowlers"] = DiscordFieldFormatter.JoinLines([.. lines]) }),
                ct);

            var now = clock.GetUtcNow();

            foreach (var difference in batch.SelectMany(group => group))
            {
                difference.MarkAlerted(now);
            }

            await db.SaveChangesAsync(ct);
        }
    }
}
