namespace Neba.Api.Contracts.Bowlers;

/// <summary>The values the staff bowler address list accepts as its filter.</summary>
public static class BowlerAddressFilterValues
{
    /// <summary>Has an address that is not verified. The default.</summary>
    public const string Unverified = "unverified";

    /// <summary>Has no address, or only a region.</summary>
    public const string NoAddress = "noAddress";

    /// <summary>Marked as impossible to verify.</summary>
    public const string CannotBeVerified = "cannotBeVerified";

    /// <summary>A verified address that has not reached the management software.</summary>
    public const string NotSent = "notSent";

    /// <summary>Has a verified address.</summary>
    public const string Verified = "verified";

    /// <summary>Every living bowler.</summary>
    public const string All = "all";
}
