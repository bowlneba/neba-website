using Ardalis.SmartEnum;

namespace Neba.Api.Features.Bowlers;

/// <summary>Which living bowlers the staff address list shows.</summary>
internal sealed class BowlerAddressFilter
    : SmartEnum<BowlerAddressFilter>
{
    /// <summary>Has an address without coordinates, not marked as impossible to verify. The default.</summary>
    public static readonly BowlerAddressFilter Unverified = new("unverified", 0);

    /// <summary>Has no address, or only a region.</summary>
    public static readonly BowlerAddressFilter NoAddress = new("noAddress", 1);

    /// <summary>Has an address that staff marked as impossible to verify.</summary>
    public static readonly BowlerAddressFilter CannotBeVerified = new("cannotBeVerified", 2);

    /// <summary>A verified address that has not reached the management software.</summary>
    public static readonly BowlerAddressFilter NotSent = new("notSent", 3);

    /// <summary>Has an address with coordinates.</summary>
    public static readonly BowlerAddressFilter Verified = new("verified", 4);

    /// <summary>Every living bowler.</summary>
    public static readonly BowlerAddressFilter All = new("all", 5);

    private BowlerAddressFilter(string name, int value)
        : base(name, value)
    { }
}
