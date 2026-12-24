namespace Neba.Website.Server.LiveUpdates;

internal interface ITournamentChangeStreams
{
    /// <summary>Starts watching a tournament. Dispose the result to stop.</summary>
    ITournamentChangeWatch Watch(string tournamentId);
}
