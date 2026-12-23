using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// Says that something about a tournament changed, never what. The reader asks for the data again.
/// </summary>
internal sealed record LiveUpdate(TournamentId TournamentId, string Kind)
{
    /// <summary>The Postgres channel every API copy listens on.</summary>
    public const string Channel = "live_updates";

    private const char Separator = ':';

    /// <summary>The text sent through Postgres.</summary>
    public string ToPayload()
        => $"{TournamentId.Value}{Separator}{Kind}";

    /// <summary>Reads a payload back; null when it is not one of ours.</summary>
    public static LiveUpdate? FromPayload(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var parts = payload.Split(Separator);

        return parts is [var id, { Length: > 0 } kind] && Ulid.TryParse(id, out _)
            ? new LiveUpdate(new TournamentId(id), kind)
            : null;
    }
}
