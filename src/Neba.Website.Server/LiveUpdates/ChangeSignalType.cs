namespace Neba.Website.Server.LiveUpdates;

internal enum ChangeSignalType
{
    /// <summary>The stream is open. Read now: anything may have changed before it was.</summary>
    Listening,

    /// <summary>Something of <see cref="ChangeSignal.Kind"/> changed.</summary>
    Changed,

    /// <summary>The stream is down.</summary>
    Down
}
