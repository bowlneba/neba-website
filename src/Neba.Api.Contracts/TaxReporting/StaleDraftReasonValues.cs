namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a draft is out of date.</summary>
public static class StaleDraftReasonValues
{
    /// <summary>The earnings changed.</summary>
    public const string Amount = "amount";

    /// <summary>The bowler's name changed.</summary>
    public const string Name = "name";

    /// <summary>The bowler's email changed.</summary>
    public const string Email = "email";

    /// <summary>The mailing address changed.</summary>
    public const string Address = "address";

    /// <summary>The SSN changed.</summary>
    public const string Ssn = "ssn";

    /// <summary>The bowler can no longer be filed as things stand.</summary>
    public const string NoLongerEligible = "noLongerEligible";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Amount, Name, Email, Address, Ssn, NoLongerEligible];
}
