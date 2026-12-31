using ErrorOr;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class TournamentArtifactErrors
{
    public static Error NameRequired
        => Error.Validation("TournamentArtifact.NameRequired", "A name is required.");

    public static Error NameTooLong
        => Error.Validation("TournamentArtifact.NameTooLong",
            $"A name can have {TournamentArtifactLimits.MaxNameLength} characters at most.");

    public static Error SquadNotInTournament
        => Error.Validation("TournamentArtifact.SquadNotInTournament", "That squad is not part of this tournament.");

    public static Error UsbcCopyStaysStaffOnly
        => Error.Validation("TournamentArtifact.UsbcCopyStaysStaffOnly",
            "The USBC copy holds member IDs and cannot be public.");

    public static Error FileNotUploaded
        => Error.Validation("TournamentArtifact.FileNotUploaded", "Upload the file again.");

    public static Error TournamentNotFound(TournamentId id)
        => Error.NotFound("TournamentArtifact.TournamentNotFound", $"Tournament {id} was not found.");

    public static Error NotFound(TournamentArtifactId id)
        => Error.NotFound("TournamentArtifact.NotFound", $"Artifact {id} was not found.");
}