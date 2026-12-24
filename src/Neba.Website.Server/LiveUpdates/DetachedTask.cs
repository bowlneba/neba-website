namespace Neba.Website.Server.LiveUpdates;

internal static class DetachedTask
{
    /// <summary>
    /// Starts work that belongs to the whole server, not to the visitor who happened to start it. Without this the
    /// work would carry that visitor's address and sign-in token on every call it makes, for as long as it runs.
    /// </summary>
    public static Task StartAsync(Func<Task> work)
    {
        using (ExecutionContext.SuppressFlow())
        {
            // The flow must be restored on the thread that suppressed it, so this cannot await inside the using.
#pragma warning disable RCS1229
            return Task.Run(work);
#pragma warning restore RCS1229
        }
    }
}