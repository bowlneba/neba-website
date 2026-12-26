namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed record SquadRegistrationsDto
{
    public required IReadOnlyCollection<RegistrationDto> Registrations { get; init; }

    public required IReadOnlyCollection<LanePairDto> LanePairs { get; init; }

    public required bool AllPairsKnown { get; init; }

    public required IReadOnlyCollection<SquadSideCutDto> SideCuts { get; init; }
}