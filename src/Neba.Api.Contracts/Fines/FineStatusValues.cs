namespace Neba.Api.Contracts.Fines;

/// <summary>What the year's list can be narrowed to. The names of FineStatus.</summary>
public static class FineStatusValues
{
    /// <summary>The bowler owes it.</summary>
    public const string Unpaid = "Unpaid";

    /// <summary>Paid in full.</summary>
    public const string Paid = "Paid";

    /// <summary>The bowler was let off.</summary>
    public const string Waived = "Waived";
}
