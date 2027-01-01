using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.ServiceDefaults.Time;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.Lineage;

// The page's text and parsing, kept out of markup.
internal static class LineageView
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public const string Dash = "\u2013";

    public static string Count(int? value) => value?.ToString("N0", Culture) ?? Dash;

    public static string Money(decimal? value) => value?.ToString("C2", Culture) ?? Dash;

    // What an amount box shows.
    public static string Input(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;

    // Empty is allowed and means none. False when the text is not a number.
    public static bool TryAmount(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        // No thousands separators: "50,00" would read as 5000.
        const NumberStyles style = NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        var parsed = decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var number);
        value = parsed ? number : null;
        return parsed;
    }

    public static string SquadStart(DateTimeOffset starts) => starts.ToString("ddd h:mm tt", Culture);

    public static string Made(DateTimeOffset madeAtUtc)
        => NebaTime.ToEastern(madeAtUtc).ToString("MMM d, yyyy 'at' h:mm tt", Culture);

    // "1 squad without all scores, finals not decided."
    public static string Why(LineageResponse lineage)
    {
        if (lineage.IsFinal)
        {
            return "Every squad is bowled and the finals games are in.";
        }

        var projected = lineage.Squads.Count(s => s.Source == "Projected");
        var parts = new List<string>(2);

        if (lineage.Squads.Count == 0)
        {
            parts.Add("no squads yet");
        }
        else if (projected > 0)
        {
            // Teams means Baker, which has no scores: its squad is projected only until it starts.
            parts.Add("squad".ToQuantity(projected) + (lineage.Teams is null ? " without all scores" : " not started"));
        }

        if (lineage.FinalsSource == "Projected")
        {
            parts.Add("finals not decided");
        }
        else if (lineage.FinalsSource == "Unknown")
        {
            parts.Add("finals games not entered");
        }

        var line = string.Join(", ", parts);
        return line.Length == 0 ? "Not every figure is in." : char.ToUpperInvariant(line[0]) + line[1..] + ".";
    }

    // "Finals games (projected, 32 finalists)" while the games come from the finalist count.
    public static string FinalsLabel(int? finalists)
        => finalists is { } count ? $"Finals games (projected, {"finalist".ToQuantity(count)})" : "Finals games";

    // Why Make official is off; null when it is not.
    public static string? Blocked(LineageResponse lineage) => lineage switch
    {
        { LineageRate: null } => "Set and save the lineage rate first.",
        { QualifyingGames: null } => "The tournament has no number of games per squad.",
        { FinalsGames: null } => "Enter and save the finals games first.",
        _ => null
    };
}