using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The staff action a filing records.</summary>
internal sealed class TaxFilingKind
    : SmartEnum<TaxFilingKind>
{
    public static readonly TaxFilingKind Prepare = new(TaxFilingKindValues.Prepare, 1);
    public static readonly TaxFilingKind File = new(TaxFilingKindValues.File, 2);
    public static readonly TaxFilingKind Discard = new(TaxFilingKindValues.Discard, 3);
    public static readonly TaxFilingKind Mail = new(TaxFilingKindValues.Mail, 4);

    private TaxFilingKind(string name, int value)
        : base(name, value)
    {
    }
}
