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
            return Task.Run(work);
        }
    }
}
