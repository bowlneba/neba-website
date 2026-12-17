using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>How a bowler gets their copy. Fixed when the draft is prepared.</summary>
internal sealed class DeliveryMethod
    : SmartEnum<DeliveryMethod>
{
    public static readonly DeliveryMethod OnlineAccess = new(DeliveryMethodValues.OnlineAccess, 1);
    public static readonly DeliveryMethod PostalAndOnline = new(DeliveryMethodValues.PostalAndOnline, 2);
    public static readonly DeliveryMethod PostalOnly = new(DeliveryMethodValues.PostalOnly, 3);

    private DeliveryMethod(string name, int value)
        : base(name, value)
    {
    }

    public bool IncludesMail => this != OnlineAccess;

    public bool IncludesEmail => this != PostalOnly;

    public static DeliveryMethod For(bool hasEmail, int taxYear, DateTimeOffset now)
    {
        return (hasEmail, TaxFilingCalendar.IsAutomaticMailDue(taxYear, now)) switch
        {
            (false, _) => PostalOnly,
            (_, true) => PostalAndOnline,
            _ => OnlineAccess,
        };
    }
}