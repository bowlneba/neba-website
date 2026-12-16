using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// A field where the software's value differs from the value the website owns.
/// </summary>
internal sealed class BowlerTaxDifference
{
    private BowlerTaxDifference()
    {
    }

    public BowlerId BowlerId { get; private init; }

    public OwnedField Field { get; private init; } = null!;

    public DateTimeOffset FirstSeenAtUtc { get; private init; }

    public DateTimeOffset? AlertedAtUtc { get; private set; }

    // The key is the bowler and the field, both typed, so there is nothing here to refuse.
    internal static ErrorOr<BowlerTaxDifference> Create(BowlerId bowlerId, OwnedField field, DateTimeOffset now)
        => new BowlerTaxDifference { BowlerId = bowlerId, Field = field, FirstSeenAtUtc = now };

    internal void MarkAlerted(DateTimeOffset now) => AlertedAtUtc = now;
}