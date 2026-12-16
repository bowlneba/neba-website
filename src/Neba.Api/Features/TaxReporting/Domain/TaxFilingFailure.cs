using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a filing action failed. Our own codes only, never vendor text.</summary>
internal sealed class TaxFilingFailure
    : SmartEnum<TaxFilingFailure>
{
    public static readonly TaxFilingFailure NotSent = new(TaxFilingFailureValues.NotSent, 1);
    public static readonly TaxFilingFailure NoCredit = new(TaxFilingFailureValues.NoCredit, 2);
    public static readonly TaxFilingFailure RateLimited = new(TaxFilingFailureValues.RateLimited, 3);
    public static readonly TaxFilingFailure Refused = new(TaxFilingFailureValues.Refused, 4);
    public static readonly TaxFilingFailure ResultUnknown = new(TaxFilingFailureValues.ResultUnknown, 5);
    public static readonly TaxFilingFailure TimedOut = new(TaxFilingFailureValues.TimedOut, 6);
    public static readonly TaxFilingFailure NotAuthorized = new(TaxFilingFailureValues.NotAuthorized, 7);
    public static readonly TaxFilingFailure OutOfDate = new(TaxFilingFailureValues.OutOfDate, 8);

    private TaxFilingFailure(string name, int value)
        : base(name, value)
    {
    }
}
