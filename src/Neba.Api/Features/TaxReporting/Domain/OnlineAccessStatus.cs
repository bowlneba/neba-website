using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where the emailed copy stands.</summary>
internal sealed class OnlineAccessStatus
    : SmartEnum<OnlineAccessStatus>
{
    public static readonly OnlineAccessStatus Created = new(OnlineAccessStatusValues.Created, 1);
    public static readonly OnlineAccessStatus Ordered = new(OnlineAccessStatusValues.Ordered, 2);
    public static readonly OnlineAccessStatus EmailSent = new(OnlineAccessStatusValues.EmailSent, 3);

    private OnlineAccessStatus(string name, int value)
        : base(name, value)
    {
    }
}
