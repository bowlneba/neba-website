using Ardalis.SmartEnum;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A condition staff are told about once. Each has its own "alerted at" column.</summary>
internal sealed class TaxReturnAlert
    : SmartEnum<TaxReturnAlert>
{
    public static readonly TaxReturnAlert Rejected = new(nameof(Rejected), 1);
    public static readonly TaxReturnAlert Stuck = new(nameof(Stuck), 2);
    public static readonly TaxReturnAlert UnknownStatus = new(nameof(UnknownStatus), 3);
    public static readonly TaxReturnAlert MailFailed = new(nameof(MailFailed), 4);
    public static readonly TaxReturnAlert FoundSent = new(nameof(FoundSent), 5);

    /// <summary>A draft removed, or a send that never happened.</summary>
    public static readonly TaxReturnAlert Reset = new(nameof(Reset), 6);

    private TaxReturnAlert(string name, int value)
        : base(name, value)
    {
    }
}
