using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.Fines;

/// <summary>One fine given to one bowler.</summary>
public sealed record BowlerFineResponse
{
    /// <summary>The fine's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string Id { get; init; }

    /// <summary>Who was fined.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string BowlerId { get; init; }

    /// <summary>The last name first.</summary>
    /// <example>Pell, Marcus</example>
    [PersonalData]
    public required string BowlerName { get; init; }

    /// <summary>Which entry in the list it is.</summary>
    /// <example>01MAJNHX00GSTKNDXGQV1KTCZM</example>
    public required string FineTemplateId { get; init; }

    /// <summary>The name it was given under.</summary>
    /// <example>Improper shirt</example>
    public required string Name { get; init; }

    /// <summary>What the bowler owes, or paid.</summary>
    /// <example>10.00</example>
    public required decimal Amount { get; init; }

    /// <summary>What staff wrote about it.</summary>
    /// <example>No name tag.</example>
    [PrivateData]
    public string? Note { get; init; }

    /// <summary>Unpaid, Paid or Waived.</summary>
    /// <example>Unpaid</example>
    [OpenApiSmartEnum("FineStatus")]
    public required string Status { get; init; }

    /// <summary>The tournament it was given at.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string GivenTournamentId { get; init; }

    /// <summary>That tournament's name.</summary>
    /// <example>January Singles</example>
    public required string GivenTournamentName { get; init; }

    /// <summary>That tournament's first day.</summary>
    /// <example>2027-01-09</example>
    public required DateOnly GivenTournamentStartDate { get; init; }

    /// <summary>The squad it was given on, if one.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? GivenSquadId { get; init; }

    /// <summary>When that squad bowls, Eastern time.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public DateTimeOffset? GivenSquadStartsAt { get; init; }

    /// <summary>The day it was paid.</summary>
    /// <example>2027-01-09</example>
    public DateOnly? PaidOn { get; init; }

    /// <summary>Where it was paid; none for a payment between tournaments.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? PaidTournamentId { get; init; }

    /// <summary>That tournament's name.</summary>
    /// <example>February Doubles</example>
    public string? PaidTournamentName { get; init; }

    /// <summary>The squad it was paid on; none for the finals or between tournaments.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public string? PaidSquadId { get; init; }

    /// <summary>When that squad bowls, Eastern time.</summary>
    /// <example>2027-02-06T09:00:00-05:00</example>
    public DateTimeOffset? PaidSquadStartsAt { get; init; }

    /// <summary>Why the bowler was let off.</summary>
    /// <example>First time.</example>
    [PrivateData]
    public string? WaiveReason { get; init; }

    /// <summary>The version to send back with a change.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }
}