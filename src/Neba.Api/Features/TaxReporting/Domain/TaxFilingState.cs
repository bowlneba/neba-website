using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>How far a filing action has got.</summary>
internal sealed class TaxFilingState
    : SmartEnum<TaxFilingState>
{
    public static readonly TaxFilingState Queued = new(TaxFilingStateValues.Queued, 1);
    public static readonly TaxFilingState Running = new(TaxFilingStateValues.Running, 2);
    public static readonly TaxFilingState Completed = new(TaxFilingStateValues.Completed, 3);
    public static readonly TaxFilingState Failed = new(TaxFilingStateValues.Failed, 4);

    private TaxFilingState(string name, int value)
        : base(name, value)
    {
    }

    public bool IsFinished => this == Completed || this == Failed;
}
