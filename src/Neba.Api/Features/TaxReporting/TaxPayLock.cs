using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One lock per tax year, held by every pay write. Without it a year can be marked complete while an amount changes,
/// each save not seeing the other. Read the year's rows only after taking it.
/// </summary>
internal sealed class TaxPayLock(IKeyedLockProvider locks)
{
    public static readonly TimeSpan RequestWait = TimeSpan.FromSeconds(10);

    public static string Key(int year) => $"tax-pay:{year}";

    public Task<IDisposable?> AcquireAsync(int year, CancellationToken ct)
        => locks.TryAcquireAsync(Key(year), RequestWait, ct);
}