using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines.Domain;

internal static class FineAmount
{
    /// <summary>Above zero, in whole cents, and at most <see cref="FineLimits.MaxAmount"/>.</summary>
    public static bool IsValid(decimal amount)
        => amount > 0 && amount <= FineLimits.MaxAmount && decimal.Round(amount, 2) == amount;
}
