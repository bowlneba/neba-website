using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting;

/// <summary>One lock per form and year. Load tracked rows only after taking it.</summary>
internal sealed class FilingLock(IKeyedLockProvider locks)
{
    public static readonly TimeSpan RequestWait = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan JobWait = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan PollWait = TimeSpan.FromSeconds(5);

    public static string Key(TaxFilingKey key) => $"tax-filing:{key.Form.Name}:{key.TaxYear}";

    public Task<IDisposable?> AcquireAsync(TaxFilingKey key, TimeSpan wait, CancellationToken ct)
        => locks.TryAcquireAsync(Key(key), wait, ct);
}
