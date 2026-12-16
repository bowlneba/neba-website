using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where a tax return stands. The values are stored, and the unique indexes filter on them.</summary>
internal sealed class TaxReturnStatus
    : SmartEnum<TaxReturnStatus>
{
    public static readonly TaxReturnStatus Preparing = new(TaxReturnStatusValues.Preparing, 1);
    public static readonly TaxReturnStatus Prepared = new(TaxReturnStatusValues.Prepared, 2);
    public static readonly TaxReturnStatus Filing = new(TaxReturnStatusValues.Filing, 3);
    public static readonly TaxReturnStatus Filed = new(TaxReturnStatusValues.Filed, 4);
    public static readonly TaxReturnStatus Accepted = new(TaxReturnStatusValues.Accepted, 5);
    public static readonly TaxReturnStatus Rejected = new(TaxReturnStatusValues.Rejected, 6);
    public static readonly TaxReturnStatus Error = new(TaxReturnStatusValues.Error, 7);
    public static readonly TaxReturnStatus Discarded = new(TaxReturnStatusValues.Discarded, 8);

    private TaxReturnStatus(string name, int value)
        : base(name, value)
    {
    }

    /// <summary>A live return holds its bowler's place for the form and year.</summary>
    public bool IsLive => this != Rejected && this != Discarded;

    public bool IsSent => this == Filed || this == Accepted;
}
