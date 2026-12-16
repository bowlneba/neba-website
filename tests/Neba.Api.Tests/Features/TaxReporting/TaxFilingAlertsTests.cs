using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingAlertsTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly List<DiscordAlert> _alerts = [];
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private TaxFilingAlerts Alerts(AppDbContext db)
        => new(db, TinTestLocks.Granting().Object, _notifier.Object, TaxFilingSeed.Clock(),
            NullLogger<TaxFilingAlerts>.Instance);

    [Fact(DisplayName = "Rejected returns should be posted ten at a time, once, with no name or amount")]
    public async Task SendOwedAsync_ShouldPostTenPerAlert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var people = Enumerable.Range(0, 11)
            .Select(i => ($"Zeb{(char)('a' + i)}", "Quill", $"5234567{i:00}", 2_500m + i))
            .ToList();
        var bowlers = await TaxFilingSeed.BowlersAsync(fixture, people, ct);
        var prepare = TaxFilingFactory.CreateCompleted(returnCount: 11);
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File, returnCount: 11);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        var rows = bowlers.Select((bowler, i) =>
        {
            var row = TaxReturnFactory.CreateFiled(file, prepare, bowler.Id,
                TaxReturnDraftInputFactory.Create(ssnHash: TinTestHash(i)));
            row.Reject("F00-000001", "TIN", TaxFilingSeed.Now);

            return row;
        }).ToList();
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], rows, ct);

        // Act
        await using (var db = fixture.CreateDbContext())
        {
            await Alerts(db).SendOwedAsync(ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await Alerts(db).SendOwedAsync(ct);
        }

        // Assert
        _alerts.Count.ShouldBe(2);
        var text = string.Join('\n', _alerts.SelectMany(alert => alert.Metadata!.Values));
        text.Split('\n').Length.ShouldBe(11);
        text.ShouldNotContain("Quill");
        text.ShouldNotContain("2500");
    }

    [Fact(DisplayName = "A finished send should be posted once with ids and counts")]
    public async Task SendOwedAsync_ShouldPostFiling()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File, returnCount: 4);
        await TaxFilingSeed.SaveAsync(fixture, [file], [], ct);

        // Act
        await using (var db = fixture.CreateDbContext())
        {
            await Alerts(db).SendOwedAsync(ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await Alerts(db).SendOwedAsync(ct);
        }

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("1099 returns sent");
        alert.Metadata!["Returns"].ShouldBe("4");
    }

    [Fact(DisplayName = "An automatic mail order should post the count")]
    public async Task SendMailOrderedAsync_ShouldPostCount()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();

        // Act
        await Alerts(db).SendMailOrderedAsync(TaxFilingSeed.Key, 7, TestContext.Current.CancellationToken);

        // Assert
        _alerts.ShouldHaveSingleItem().Metadata!["Count"].ShouldBe("7");
    }

    private static string TinTestHash(int index) => $"{index:00}{new string('h', 41)}=";
}
