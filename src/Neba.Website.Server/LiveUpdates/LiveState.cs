namespace Neba.Website.Server.LiveUpdates;

/// <summary>Whether a page is being kept up to date.</summary>
public enum LiveState
{
    /// <summary>Nothing has been read yet.</summary>
    Connecting,

    /// <summary>Changes show as they happen.</summary>
    Live,

    /// <summary>The link to the API is down. The page shows what it last had.</summary>
    Reconnecting,

    /// <summary>The link has been down so long that the visitor should not rely on the page.</summary>
    Off
}
