namespace Neba.Website.Server.Management;

/// <summary>How far Home has got with one module's waiting work.</summary>
public enum WaitingWorkStatus
{
    /// <summary>Asked, with no answer yet.</summary>
    Loading,

    /// <summary>Answered. There may be no lines.</summary>
    Loaded,

    /// <summary>Could not be checked. Work may be waiting.</summary>
    Failed,
}

/// <summary>
/// What Home knows about one module's waiting work. Public because it is a component parameter.
/// </summary>
public sealed class WaitingWorkGroup
{
    internal WaitingWorkGroup(IWaitingWorkSource source) => Source = source;

    internal IWaitingWorkSource Source { get; }

    /// <summary>The module's name, for its heading.</summary>
    public string ModuleName => Source.Owner.Name;

    /// <summary>Whether the lines can be trusted.</summary>
    public WaitingWorkStatus Status { get; private set; }

    /// <summary>The lines that have something waiting.</summary>
    public IReadOnlyCollection<WaitingWork> Lines { get; private set; } = [];

    internal void MarkLoading() => Set(WaitingWorkStatus.Loading, []);

    internal void MarkLoaded(IReadOnlyCollection<WaitingWork> lines)
        => Set(WaitingWorkStatus.Loaded, [.. lines.Where(line => line.Count > 0)]);

    internal void MarkFailed() => Set(WaitingWorkStatus.Failed, []);

    private void Set(WaitingWorkStatus status, IReadOnlyCollection<WaitingWork> lines)
    {
        Status = status;
        Lines = lines;
    }
}