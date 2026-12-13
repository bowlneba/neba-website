using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Encryption;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>
/// The tax profile services the Software sync jobs take, over a test database.
/// </summary>
internal static class TinTestServices
{
    public static TinProfiles Profiles(AppDbContext db)
        => new(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), TinTestLocks.Granting().Object);

    // With no notifier, the alert must not be sent: the strict mock has no setup.
    public static TinDifferenceAlerts Alerts(AppDbContext db, IManualInterventionNotifier? notifier = null)
        => new(
            db,
            TinTestLocks.Granting().Object,
            notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object,
            TimeProvider.System);
}
