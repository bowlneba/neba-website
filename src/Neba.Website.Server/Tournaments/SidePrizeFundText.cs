using System.Globalization;

namespace Neba.Website.Server.Tournaments;

/// <summary>How side prize fund rules and money are worded, the same on every page.</summary>
internal static class SidePrizeFundText
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>"$100" or "$100.50", never "$100.5".</summary>
    public static string Money(decimal amount)
        => amount.ToString(amount == decimal.Truncate(amount) ? "C0" : "C2", Culture);

    /// <summary>"under 18", "50 and over", "13 to 17", or null when age does not matter.</summary>
    public static string? Ages(int? minimum, int? maximum) => (minimum, maximum) switch
    {
        (null, null) => null,
        (null, { } max) => string.Create(Culture, $"under {max + 1}"),
        ({ } min, null) => string.Create(Culture, $"{min} and over"),
        ({ } min, { } max) => string.Create(Culture, $"{min} to {max}")
    };

    /// <summary>"Under 18", "Women, 50 and over". The gender is "Female", "Male" or null.</summary>
    public static string WhoCanWin(int? minimum, int? maximum, string? gender)
    {
        var who = gender switch { "Female" => "Women", "Male" => "Men", _ => null };
        var text = string.Join(", ", new[] { who, Ages(minimum, maximum) }.OfType<string>());

        return text.Length == 0 ? "Anyone" : char.ToUpper(text[0], Culture) + text[1..];
    }

    /// <summary>"For bowlers under 18 on October 17." Maximum age counts on the first day, minimum on the last.</summary>
    public static string Sentence(int? minimum, int? maximum, string? gender, DateOnly start, DateOnly end)
    {
        var who = gender switch { "Female" => "women", "Male" => "men", _ => "bowlers" };

        return (minimum, maximum) switch
        {
            (null, null) => $"For {who}.",
            (null, { }) => $"For {who} {Ages(null, maximum)} on {Day(start)}.",
            ({ }, null) => $"For {who} {Ages(minimum, null)} on {Day(end)}.",
            _ => string.Create(Culture, $"For {who} at least {minimum} on {Day(end)} and no older than {maximum} on {Day(start)}.")
        };
    }

    /// <summary>"October 17".</summary>
    public static string Day(DateOnly date) => date.ToString("MMMM d", Culture);
}
