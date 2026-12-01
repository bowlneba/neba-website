using ErrorOr;

namespace Neba.Website.Server.Management;

/// <summary>
/// A module's lines on Home. One per module at most, registered as a scoped service.
/// </summary>
internal interface IWaitingWorkSource
{
    /// <summary>The module these lines belong to. Home asks only when the person may open it.</summary>
    ManagementModule Owner { get; }

    Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken);
}