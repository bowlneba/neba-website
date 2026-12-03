using Ardalis.SmartEnum;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>The state of an outstanding send of a bowler's address to the organization management software.</summary>
public sealed class SoftwareAddressStatus
    : SmartEnum<SoftwareAddressStatus>
{
    /// <summary>Queued and not yet finished.</summary>
    public static readonly SoftwareAddressStatus Pending = new(nameof(Pending), 1);

    /// <summary>Failed after the last retry.</summary>
    public static readonly SoftwareAddressStatus Failed = new(nameof(Failed), 2);

    /// <summary>Does not fit the software's columns.</summary>
    public static readonly SoftwareAddressStatus TooLong = new(nameof(TooLong), 3);

    /// <summary>The software's address is no longer the one last synced.</summary>
    public static readonly SoftwareAddressStatus ChangedInSoftware = new(nameof(ChangedInSoftware), 4);

    private SoftwareAddressStatus(string name, int value)
        : base(name, value)
    { }
}
