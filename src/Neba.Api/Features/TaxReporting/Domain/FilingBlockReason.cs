using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a bowler's return cannot be prepared.</summary>
internal sealed class FilingBlockReason
    : SmartEnum<FilingBlockReason>
{
    public static readonly FilingBlockReason NoSsn = new(FilingBlockReasonValues.NoSsn, 1);
    public static readonly FilingBlockReason TinNotVerified = new(FilingBlockReasonValues.TinNotVerified, 2);
    public static readonly FilingBlockReason NoAddress = new(FilingBlockReasonValues.NoAddress, 3);
    public static readonly FilingBlockReason NameTooLong = new(FilingBlockReasonValues.NameTooLong, 4);
    public static readonly FilingBlockReason NameNotSendable = new(FilingBlockReasonValues.NameNotSendable, 5);
    public static readonly FilingBlockReason AddressTooLong = new(FilingBlockReasonValues.AddressTooLong, 6);
    public static readonly FilingBlockReason SharedSsn = new(FilingBlockReasonValues.SharedSsn, 7);

    private FilingBlockReason(string name, int value)
        : base(name, value)
    {
    }
}
