using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// An action staff took on a tax profile.
/// </summary>
internal sealed class TaxProfileAction
    : SmartEnum<TaxProfileAction>
{
    public static readonly TaxProfileAction ManuallyVerified = new(TaxProfileActionValues.ManuallyVerified, 1);
    public static readonly TaxProfileAction LegalNameChanged = new(TaxProfileActionValues.LegalNameChanged, 2);
    public static readonly TaxProfileAction ReturnedToSoftware = new(TaxProfileActionValues.ReturnedToSoftware, 3);
    public static readonly TaxProfileAction NicknameChanged = new(TaxProfileActionValues.NicknameChanged, 4);

    private TaxProfileAction(string name, int value)
        : base(name, value)
    {
    }
}