using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// One bowler's place in one squad, reserved or paid.
/// </summary>
public sealed class Registration : AggregateRoot
{
    private Registration()
    { }

    /// <summary>
    /// Gets the unique identifier for this registration.
    /// </summary>
    public RegistrationId Id { get; private set; }

    /// <summary>
    /// Gets the squad the bowler is registered for.
    /// </summary>
    public SquadId SquadId { get; private set; }

    /// <summary>
    /// Gets the registered bowler.
    /// </summary>
    public BowlerId BowlerId { get; private set; }

    /// <summary>
    /// Gets whether the registration is reserved or paid.
    /// </summary>
    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Reserved;

    /// <summary>
    /// Gets the bowler's starting lane and spot; null until one is assigned.
    /// </summary>
    public LaneAssignment? LaneAssignment { get; private set; }

    /// <summary>
    /// Gets the membership bought with this registration, if any.
    /// </summary>
    public BowlerMembershipId? BowlerMembershipId { get; private set; }

    /// <summary>
    /// Gets the check-in's identifier in the organization management software (nebamgmt-v3);
    /// null for registrations created in this system.
    /// </summary>
    public int? LegacyId { get; private set; }

    // EF-only navigations for the foreign keys in RegistrationConfiguration (same pattern as SquadScore).
    internal Squad Squad { get; private set; } = null!;
    internal Bowler Bowler { get; private set; } = null!;

    /// <summary>
    /// Copies a check-in from the organization management software as stored.
    /// </summary>
    internal static ErrorOr<Registration> CreateFromLegacy(
        int legacyId,
        SquadId squadId,
        BowlerId bowlerId,
        RegistrationStatus status,
        LaneAssignment? laneAssignment,
        BowlerMembershipId? bowlerMembershipId)
    {
        ArgumentNullException.ThrowIfNull(status);

        return legacyId <= 0
            ? RegistrationErrors.InvalidLegacyId
            : new Registration
            {
                Id = RegistrationId.New(),
                LegacyId = legacyId,
                SquadId = squadId,
                BowlerId = bowlerId,
                Status = status,
                LaneAssignment = laneAssignment,
                BowlerMembershipId = bowlerMembershipId
            };
    }

    /// <summary>
    /// Matches this registration to its check-in. Returns whether anything changed.
    /// </summary>
    internal bool UpdateFromLegacy(
        RegistrationStatus status,
        LaneAssignment? laneAssignment,
        BowlerMembershipId? bowlerMembershipId)
    {
        ArgumentNullException.ThrowIfNull(status);

        if (Status == status && LaneAssignment == laneAssignment && BowlerMembershipId == bowlerMembershipId)
        {
            return false;
        }

        Status = status;
        LaneAssignment = laneAssignment;
        BowlerMembershipId = bowlerMembershipId;

        return true;
    }
}
