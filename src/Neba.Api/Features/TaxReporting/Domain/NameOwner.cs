using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Who owns a bowler's legal name and SSN.
/// </summary>
internal sealed class NameOwner
    : SmartEnum<NameOwner>
{
    public static readonly NameOwner Software = new(NameOwnerValues.Software, 1);
    public static readonly NameOwner Website = new(NameOwnerValues.Website, 2);
    public static readonly NameOwner WebsiteName = new(NameOwnerValues.WebsiteName, 3);

    private NameOwner(string name, int value)
        : base(name, value)
    {
    }
}