using System.Globalization;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>
/// Why a tournament's state blocks an action on this page, or null when it does not. The API decides again on each save.
/// </summary>
internal sealed record TournamentFineRules
{
    private const string Completed = "Completed";
    private const string Cancelled = "Cancelled";

    public string? WhyNoGive { get; private init; }

    public string? WhyNoPay { get; private init; }

    public string? WhyNoUndo { get; private init; }

    /// <summary>Payments here have closed for good, so later ones go in the Management Portal.</summary>
    public bool PaysInManagement { get; private init; }

    /// <summary>The rules for a tournament on a day.</summary>
    /// <param name="status">The tournament's status name.</param>
    /// <param name="startDate">Its first day.</param>
    /// <param name="today">Today in Eastern time.</param>
    public static TournamentFineRules For(string status, DateOnly startDate, DateOnly today)
        => status switch
        {
            Completed => new()
            {
                WhyNoPay = "This tournament is complete, so payments here are closed.",
                WhyNoUndo = "This tournament is complete, so its payments can't be undone.",
                PaysInManagement = true,
            },
            Cancelled => new()
            {
                WhyNoGive = "This tournament was cancelled.",
                WhyNoPay = "This tournament was cancelled, so no fines can be paid here.",
            },
            _ when today < startDate => new()
            {
                WhyNoGive = "Fines can be given from " + FirstDay(startDate) + ", the first day.",
                WhyNoPay = "Fines can be paid here from " + FirstDay(startDate) + ", the first day.",
            },
            _ => new(),
        };

    private static string FirstDay(DateOnly date) => date.ToString("MMMM d", CultureInfo.InvariantCulture);
}
