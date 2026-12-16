using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where the mailed copy stands.</summary>
internal sealed class MailingStatus
    : SmartEnum<MailingStatus>
{
    public static readonly MailingStatus Created = new(MailingStatusValues.Created, 1);
    public static readonly MailingStatus Initiated = new(MailingStatusValues.Initiated, 2);

    private MailingStatus(string name, int value)
        : base(name, value)
    {
    }
}
