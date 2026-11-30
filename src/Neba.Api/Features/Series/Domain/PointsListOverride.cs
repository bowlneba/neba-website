using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

/// <summary>A staff pick on the point list: an added or cleared bowler. Survives every recompute until removed.</summary>
public sealed class PointsListOverride
{
    /// <summary>Unique ID.</summary>
    public required PointsListOverrideId Id { get; init; }

    /// <summary>The bowler added or cleared.</summary>
    public required BowlerId BowlerId { get; init; }

    internal Bowler Bowler { get; init; } = null!;

    /// <summary>Add or Clear.</summary>
    public OverrideKind Kind { get; private set; } = OverrideKind.Add;

    /// <summary>The bowler's points. Set for an Add, null for a Clear.</summary>
    public int? Points { get; private set; }

    /// <summary>Why the pick was made.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>The admin's user ID.</summary>
    public string CreatedBy { get; private set; } = string.Empty;

    /// <summary>When the pick was made (offset 0).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>False when the bowler has since qualified, so the pick has no effect.</summary>
    public bool Applied { get; internal set; }

    private PointsListOverride()
    { }

    internal static ErrorOr<PointsListOverride> Create(
        OverrideKind kind, BowlerId bowlerId, int? points, string reason, string createdBy, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(kind);

        if (string.IsNullOrWhiteSpace(reason))
        {
            return SeriesAdvancementErrors.OverrideReasonRequired;
        }

        var trimmed = reason.Trim();
        if (trimmed.Length > StageOverride.ReasonMaxLength)
        {
            return SeriesAdvancementErrors.OverrideReasonTooLong(StageOverride.ReasonMaxLength);
        }

        var storedPoints = kind == OverrideKind.Add ? points : null;

        return kind == OverrideKind.Add && points is not > 0
            ? SeriesAdvancementErrors.PointsRequired
            : new PointsListOverride
            {
                Id = PointsListOverrideId.New(),
                BowlerId = bowlerId,
                Kind = kind,
                Points = storedPoints,
                Reason = trimmed,
                CreatedBy = createdBy,
                CreatedAt = createdAt,
                Applied = true,
            };
    }
}