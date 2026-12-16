namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Whether a bowler's mail can be trusted to reach them.</summary>
public static class MailingCheckValues
{
    /// <summary>Checked.</summary>
    public const string Verified = "verified";

    /// <summary>Not checked.</summary>
    public const string Unverified = "unverified";

    /// <summary>Marked as impossible to check.</summary>
    public const string CannotBeVerified = "cannotBeVerified";

    /// <summary>Nothing on file.</summary>
    public const string Missing = "missing";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Verified, Unverified, CannotBeVerified, Missing];
}
