using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A tax form the website files.</summary>
internal sealed class TaxForm
    : SmartEnum<TaxForm>
{
    public static readonly TaxForm Misc1099 = new(TaxFormValues.Misc1099, 1);

    public static readonly TaxForm Nec1099 = new(TaxFormValues.Nec1099, 2);

    private TaxForm(string name, int value)
        : base(name, value)
    {
    }
}