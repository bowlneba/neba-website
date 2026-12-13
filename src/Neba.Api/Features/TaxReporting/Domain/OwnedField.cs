using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// A field the website can own.
/// </summary>
internal sealed class OwnedField
    : SmartEnum<OwnedField>
{
    public static readonly OwnedField FirstName = new(OwnedFieldValues.FirstName, 1);
    public static readonly OwnedField MiddleName = new(OwnedFieldValues.MiddleName, 2);
    public static readonly OwnedField LastName = new(OwnedFieldValues.LastName, 3);
    public static readonly OwnedField Suffix = new(OwnedFieldValues.Suffix, 4);
    public static readonly OwnedField Ssn = new(OwnedFieldValues.Ssn, 5);

    private OwnedField(string name, int value)
        : base(name, value)
    {
    }
}
