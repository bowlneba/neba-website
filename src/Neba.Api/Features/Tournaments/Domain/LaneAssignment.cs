using System.Globalization;

using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// The lane and spot a bowler starts a squad on, such as 12A.
/// </summary>
public sealed record LaneAssignment
{
    /// <summary>
    /// The highest lane number allowed.
    /// </summary>
    public const short MaxLaneNumber = 99;

    /// <summary>
    /// The most letters a spot can have.
    /// </summary>
    public const int MaxSpotLetterLength = 2;

    private LaneAssignment()
    { }

    /// <summary>
    /// The lane number.
    /// </summary>
    public short LaneNumber { get; private init; }

    /// <summary>
    /// The spot on the lane, one or two capital letters.
    /// </summary>
    public string SpotLetter { get; private init; } = string.Empty;

    internal static ErrorOr<LaneAssignment> Create(short laneNumber, string spotLetter)
    {
        ArgumentNullException.ThrowIfNull(spotLetter);

        var letter = spotLetter.Trim().ToUpperInvariant();

        var valid = laneNumber is >= 1 and <= MaxLaneNumber
            && letter.Length is >= 1 and <= MaxSpotLetterLength
            && letter.All(char.IsAsciiLetterUpper);

        return valid
            ? new LaneAssignment { LaneNumber = laneNumber, SpotLetter = letter }
            : RegistrationErrors.InvalidLaneAssignment;
    }

    /// <inheritdoc />
    public override string ToString()
        => string.Create(CultureInfo.InvariantCulture, $"{LaneNumber}{SpotLetter}");
}