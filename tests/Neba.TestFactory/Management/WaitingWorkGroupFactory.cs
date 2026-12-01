using ErrorOr;

using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class WaitingWorkGroupFactory
{
    public const WaitingWorkStatus ValidStatus = WaitingWorkStatus.Loaded;

    public static WaitingWorkGroup Create(
        string? moduleName = null,
        WaitingWorkStatus? status = null,
        IReadOnlyCollection<WaitingWork>? lines = null)
    {
        var group = new WaitingWorkGroup(CreateSource(
            module: ManagementModuleFactory.Create(name: moduleName),
            lines: lines));

        switch (status ?? ValidStatus)
        {
            case WaitingWorkStatus.Loaded:
                group.MarkLoaded(lines ?? [WaitingWorkFactory.Create()]);
                break;
            case WaitingWorkStatus.Failed:
                group.MarkFailed();
                break;
            default:
                group.MarkLoading();
                break;
        }

        return group;
    }

    /// <summary>A source that answers with <paramref name="lines"/>, or does what <paramref name="answer"/> does.</summary>
    public static IWaitingWorkSource CreateSource(
        ManagementModule? module = null,
        IReadOnlyCollection<WaitingWork>? lines = null,
        Func<CancellationToken, Task<ErrorOr<IReadOnlyCollection<WaitingWork>>>>? answer = null)
        => new StubSource(
            module ?? ManagementModuleFactory.Create(),
            answer ?? (_ => Task.FromResult((lines ?? [WaitingWorkFactory.Create()]).ToErrorOr())));

    /// <summary>A source that ignores the token and answers only once <paramref name="gate"/> is released.</summary>
    public static IWaitingWorkSource CreateGatedSource(
        SemaphoreSlim gate,
        ManagementModule? module = null,
        IReadOnlyCollection<WaitingWork>? lines = null)
        => CreateSource(module, answer: async _ =>
        {
            await gate.WaitAsync(CancellationToken.None);

            return (lines ?? [WaitingWorkFactory.Create()]).ToErrorOr();
        });

    private sealed class StubSource(
        ManagementModule module,
        Func<CancellationToken, Task<ErrorOr<IReadOnlyCollection<WaitingWork>>>> answer)
        : IWaitingWorkSource
    {
        public ManagementModule Owner => module;

        public Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken) => answer(cancellationToken);
    }
}