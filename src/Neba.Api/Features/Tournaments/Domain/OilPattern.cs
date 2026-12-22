using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Represents a bowling oil pattern, including its name, length, volume, and ratio information.
/// </summary>
public sealed class OilPattern
{
    /// <summary>The longest pattern, in feet.</summary>
    public const int MaxLength = 60;

    /// <summary>Volume, in milliliters, must be below this.</summary>
    public const decimal VolumeLimit = 100m;

    /// <summary>Each ratio must be below this.</summary>
    public const decimal RatioLimit = 100m;

    /// <summary>
    /// Gets or sets the unique identifier for the oil pattern.
    /// </summary>
    public required OilPatternId Id { get; init; }

    /// <summary>
    /// Gets or sets the name of the oil pattern.
    /// Set by <see cref="Create"/> and changed by <see cref="Update"/>.
    /// </summary>
    public string Name { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets or sets the length of the oil pattern in feet.
    /// Set by <see cref="Create"/> and changed by <see cref="Update"/>.
    /// The length of the pattern is typically categorized into short, medium, or long based on its value.
    /// For example, a pattern of 37 feet or less is considered short, 38 to 42 feet is medium, and 43 feet or more is long.
    /// See <see cref="PatternLengthCategory"/> for more information on pattern length categories.
    /// </summary>
    public int Length { get; internal set; }

    /// <summary>
    /// Gets or sets the volume of oil applied to the pattern in milliliters.
    /// Set by <see cref="Create"/> and changed by <see cref="Update"/>.
    /// The volume of oil can affect how the bowling ball interacts with the lane, influencing factors such as ball speed and hook potential.
    /// Higher volumes typically create more oil on the lane, which can lead to less friction and a longer skid phase for the bowling ball.
    /// Conversely, lower volumes may result in more friction and an earlier hook phase.
    /// Understanding the volume of oil is important for bowlers to adjust their strategies and equipment choices accordingly.
    /// See <see cref="PatternRatioCategory"/> for more information on pattern ratio categories, which also impact ball behavior on the lane.
    /// </summary>
    public decimal Volume { get; internal set; }

    /// <summary>
    /// The ratio of the average oil volume on the inner lane boards (boards L18–R18) to the average oil volume on the left outside boards (boards L3–L7).
    /// Expressed as the multiplier X in an X:1 ratio — e.g., a value of 3.5 means the center carries 3.5 times more oil than the left outside.
    /// Higher values indicate a more defined oil wall and an easier-playing pattern. A symmetric pattern will have equal left and right ratios.
    /// See <see cref="PatternRatioCategory"/> for USBC Sport Bowling thresholds.
    /// </summary>
    public decimal LeftRatio { get; internal set; }

    /// <summary>
    /// The ratio of the average oil volume on the inner lane boards (boards L18–R18) to the average oil volume on the right outside boards (boards R3–R7).
    /// Expressed as the multiplier X in an X:1 ratio — e.g., a value of 3.5 means the center carries 3.5 times more oil than the right outside.
    /// Higher values indicate a more defined oil wall and an easier-playing pattern. A symmetric pattern will have equal left and right ratios.
    /// See <see cref="PatternRatioCategory"/> for USBC Sport Bowling thresholds.
    /// </summary>
    public decimal RightRatio { get; internal set; }

    /// <summary>
    /// The optional GUID identifying this pattern in the Kegel public pattern library.
    /// When set, this value corresponds directly to the pattern's unique identifier in the Kegel system and can be used to reference the full pattern details at <c>patternlibrary.kegel.net</c>.
    /// Null for custom patterns not derived from the Kegel catalog.
    /// </summary>
    public Guid? KegelId { get; internal set; }

    /// <summary>Row version; a save over someone else's change is refused.</summary>
    public uint Version { get; internal set; }

    private readonly List<TournamentOilPattern> _tournaments = [];

    /// <summary>
    /// Navigation property for the tournaments that use this oil pattern. This collection will be empty until the relationship is properly established in the database and loaded into memory.
    /// </summary>
    public IReadOnlyCollection<TournamentOilPattern> Tournaments
        => _tournaments;

    /// <summary>
    /// Creates a new <see cref="OilPattern"/> instance after validating the supplied details.
    /// </summary>
    /// <param name="name">The name of the oil pattern.</param>
    /// <param name="length">The length of the oil pattern in feet.</param>
    /// <param name="volume">The volume of oil applied to the pattern in milliliters.</param>
    /// <param name="leftRatio">The left oil-to-dry ratio.</param>
    /// <param name="rightRatio">The right oil-to-dry ratio.</param>
    /// <param name="kegelId">The optional Kegel public pattern library identifier.</param>
    /// <returns>The created <see cref="OilPattern"/>, or a validation error.</returns>
    public static ErrorOr<OilPattern> Create(
        string name,
        int length,
        decimal volume,
        decimal leftRatio,
        decimal rightRatio,
        Guid? kegelId = null)
    {
        var valid = Validate(name, length, volume, leftRatio, rightRatio);

        if (valid.IsError)
        {
            return valid.Errors;
        }

        return new OilPattern
        {
            Id = OilPatternId.New(),
            Name = name,
            Length = length,
            Volume = volume,
            LeftRatio = leftRatio,
            RightRatio = rightRatio,
            KegelId = kegelId
        };
    }

    /// <summary>Replaces the pattern's details, under the same rules as <see cref="Create"/>.</summary>
    public ErrorOr<Updated> Update(
        string name,
        int length,
        decimal volume,
        decimal leftRatio,
        decimal rightRatio,
        Guid? kegelId)
    {
        var valid = Validate(name, length, volume, leftRatio, rightRatio);

        if (valid.IsError)
        {
            return valid.Errors;
        }

        Name = name;
        Length = length;
        Volume = volume;
        LeftRatio = leftRatio;
        RightRatio = rightRatio;
        KegelId = kegelId;

        return Result.Updated;
    }

    /// <summary>A pattern that any tournament uses cannot be deleted.</summary>
    public ErrorOr<Success> EnsureCanDelete(IReadOnlyCollection<string> tournamentNames)
    {
        ArgumentNullException.ThrowIfNull(tournamentNames);

        return tournamentNames.Count == 0
            ? Result.Success
            : OilPatternErrors.InUse(tournamentNames);
    }

    private static ErrorOr<Success> Validate(
        string name,
        int length,
        decimal volume,
        decimal leftRatio,
        decimal rightRatio)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OilPatternErrors.NameRequired;
        }

        if (length <= 0)
        {
            return OilPatternErrors.LengthMustBePositive;
        }

        if (length > MaxLength)
        {
            return OilPatternErrors.LengthTooLong;
        }

        if (volume <= 0)
        {
            return OilPatternErrors.VolumeMustBePositive;
        }

        if (volume >= VolumeLimit)
        {
            return OilPatternErrors.VolumeTooLarge;
        }

        if (leftRatio < 0)
        {
            return OilPatternErrors.LeftRatioInvalid;
        }

        if (leftRatio >= RatioLimit)
        {
            return OilPatternErrors.LeftRatioTooLarge;
        }

        if (rightRatio < 0)
        {
            return OilPatternErrors.RightRatioInvalid;
        }

        if (rightRatio >= RatioLimit)
        {
            return OilPatternErrors.RightRatioTooLarge;
        }

        return Result.Success;
    }

    /// <summary>
    /// Gets the length category of the pattern based on its length.
    /// </summary>
    public PatternLengthCategory LengthCategory
        => PatternLengthCategory.FromLength(Length);

    /// <summary>
    /// Gets the ratio category of the pattern based on the maximum ratio value.
    /// </summary>
    public PatternRatioCategory RatioCategory
        => PatternRatioCategory.FromRatios(LeftRatio, RightRatio);
}