using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Fines;

/// <summary>Text both portals use for a fine.</summary>
internal static class FineDisplay
{
    private const NumberStyles AmountStyles =
        NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowDecimalPoint;

    /// <summary>Always cents: "$10.00".</summary>
    public static string Money(decimal amount) => amount.ToString("C2", DisplayCulture.English);

    /// <summary>What an amount field starts with: "10.00".</summary>
    public static string AmountText(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>"January 16, 2027".</summary>
    public static string Date(DateOnly date) => date.ToString("MMMM d, yyyy", DisplayCulture.English);

    /// <summary>"4 fines".</summary>
    public static string Count(int fines) => "fine".ToQuantity(fines, "N0", DisplayCulture.English);

    /// <summary>The API's rule for an amount: above zero, whole cents, at most the limit.</summary>
    public static bool TryParseAmount(string? text, out decimal amount, out string? problem)
    {
        problem = null;

        if (!decimal.TryParse(text, AmountStyles, CultureInfo.InvariantCulture, out amount))
        {
            problem = "Enter an amount, like 10.00.";
        }
        else if (amount <= 0m)
        {
            problem = "Enter an amount above $0.00.";
        }
        else if (amount > FineLimits.MaxAmount)
        {
            problem = "The most you can enter is " + Money(FineLimits.MaxAmount) + ".";
        }
        else if (decimal.Round(amount, 2) != amount)
        {
            problem = "Use whole cents, like 10.00.";
        }

        return problem is null;
    }
}
