using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.Api.Features.TaxReporting.SetTaxPayAmount;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>Builds the pay write handlers over one context.</summary>
internal static class TaxPayHandlers
{
    public static readonly DateTimeOffset Now = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero);

    public static SetTaxPayAmountCommandHandler Set(
        AppDbContext db,
        RecordingBackgroundJobScheduler? scheduler = null,
        ILogger<SetTaxPayAmountCommandHandler>? logger = null,
        IKeyedLockProvider? locks = null)
        => new(
            db, new TaxPayEntryCountReader(db), new TaxPayReader(db), Lock(locks), scheduler ?? new RecordingBackgroundJobScheduler(),
            new FakeTimeProvider(Now), logger ?? NullLogger<SetTaxPayAmountCommandHandler>.Instance);

    public static RemoveTaxPayAmountCommandHandler Remove(
        AppDbContext db,
        RecordingBackgroundJobScheduler? scheduler = null,
        ILogger<RemoveTaxPayAmountCommandHandler>? logger = null,
        IKeyedLockProvider? locks = null)
        => new(
            db, new TaxPayEntryCountReader(db), new TaxPayReader(db), Lock(locks), scheduler ?? new RecordingBackgroundJobScheduler(),
            new FakeTimeProvider(Now), logger ?? NullLogger<RemoveTaxPayAmountCommandHandler>.Instance);

    public static TaxPayLock Lock(IKeyedLockProvider? locks = null)
        => new(locks ?? TinTestLocks.Granting().Object);
}