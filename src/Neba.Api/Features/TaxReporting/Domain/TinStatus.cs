using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Where a bowler's name and SSN stand with the IRS check.
/// </summary>
internal sealed class TinStatus
    : SmartEnum<TinStatus>
{
    public static readonly TinStatus Unverified = new(TinStatusValues.Unverified, 1);
    public static readonly TinStatus Pending = new(TinStatusValues.Pending, 2);
    public static readonly TinStatus Verified = new(TinStatusValues.Verified, 3);
    public static readonly TinStatus ManuallyVerified = new(TinStatusValues.ManuallyVerified, 4);
    public static readonly TinStatus Failed = new(TinStatusValues.Failed, 5);

    private TinStatus(string name, int value)
        : base(name, value)
    {
    }
}
