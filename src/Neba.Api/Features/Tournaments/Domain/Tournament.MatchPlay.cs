namespace Neba.Api.Features.Tournaments.Domain;

public sealed partial class Tournament
{
    private readonly List<TournamentFinalist> _finalists = [];
    /// <summary>The finals field.</summary>
    public IReadOnlyCollection<TournamentFinalist> Finalists => _finalists.AsReadOnly();

    private readonly List<Match> _matches = [];
    /// <summary>The finals matches.</summary>
    public IReadOnlyCollection<Match> Matches => _matches.AsReadOnly();
}
