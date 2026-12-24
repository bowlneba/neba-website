namespace Neba.Website.Server.LiveUpdates;

internal enum LiveReadResult
{
    Worked,

    /// <summary>Try again later.</summary>
    Failed,

    /// <summary>Nothing more will come, so stop.</summary>
    Finished
}
