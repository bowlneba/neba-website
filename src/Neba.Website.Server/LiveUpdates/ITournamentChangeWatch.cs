using System.Threading.Channels;

namespace Neba.Website.Server.LiveUpdates;

internal interface ITournamentChangeWatch : IDisposable
{
    ChannelReader<ChangeSignal> Signals { get; }
}
