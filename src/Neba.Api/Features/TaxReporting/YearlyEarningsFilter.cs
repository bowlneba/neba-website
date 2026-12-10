using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Which bowlers with earnings the 1099 list shows.</summary>
internal sealed class YearlyEarningsFilter
    : SmartEnum<YearlyEarningsFilter>
{
    /// <summary>Everyone with earnings, left-out bowlers included and marked. The default.</summary>
    public static readonly YearlyEarningsFilter All = new(YearlyEarningsFilterValues.All, 0);

    /// <summary>At or over the threshold, not left out.</summary>
    public static readonly YearlyEarningsFilter AtOrOver = new(YearlyEarningsFilterValues.AtOrOver, 1);

    /// <summary>At or over the threshold, not left out, with no SSN on file.</summary>
    public static readonly YearlyEarningsFilter AtOrOverNoSsn = new(YearlyEarningsFilterValues.AtOrOverNoSsn, 2);

    /// <summary>Left out: deceased, or an address outside the US.</summary>
    public static readonly YearlyEarningsFilter LeftOut = new(YearlyEarningsFilterValues.LeftOut, 3);

    private YearlyEarningsFilter(string name, int value)
        : base(name, value)
    { }
}
