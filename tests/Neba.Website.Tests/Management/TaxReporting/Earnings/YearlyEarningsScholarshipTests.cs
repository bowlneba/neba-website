using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Notifications;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsScholarshipTests : IDisposable
{
    private const string Tick = "input[type=checkbox][aria-label^=Scholarship]";
    private const string SaveButton = ".src-save button.neba-btn-primary";
    private const string UndoButton = ".src-save button.neba-btn-secondary";

    private readonly TaxEarningsHost _host = new();
    private readonly List<SetScholarshipsRequest> _saved = [];

    public void Dispose() => _host.Dispose();

    private async Task<IRenderedComponent<YearlyEarnings>> OpenRowAsync(bool canFile = true)
    {
        _host.Auth.SetPolicies(canFile
            ? [Permissions.VerifyTin.PolicyName, Permissions.FileTaxReturns.PolicyName]
            : [Permissions.VerifyTin.PolicyName]);
        var row = Row();
        BowlerYearlyEarningsResponse sources = SourcesFor(row) with { CanTakeScholarship = true };
        _host.SetupRows(row);
        _host.SetupSources(row.BowlerId, _host.Responses.Ok(sources));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find(".src-amount"));

        return cut;
    }

    private void SetupSave(HttpStatusCode status)
        => _host.Api.Setup(x => x.SetScholarshipsAsync(
                CurrentYear, It.IsAny<string>(), It.IsAny<SetScholarshipsRequest>(), It.IsAny<CancellationToken>()))
            .Callback((int _, string _, SetScholarshipsRequest request, CancellationToken _) => _saved.Add(request))
            .ReturnsAsync(status == HttpStatusCode.NoContent
                ? _host.Responses.Accepted()
                : _host.Responses.FailedWrite(status));

    private static bool IsDirty(IRenderedComponent<YearlyEarnings> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    [Fact(DisplayName = "Someone without Tax.File should get no tick box")]
    public async Task Row_ShouldHideTicks_WithoutFilePermission()
    {
        // Arrange & Act
        var cut = await OpenRowAsync(canFile: false);

        // Assert
        cut.FindAll(Tick).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A tick should mark the page unsaved and offer Save")]
    public async Task Tick_ShouldMarkDirty()
    {
        // Arrange
        var cut = await OpenRowAsync();

        // Act
        await cut.Find(Tick).ChangeAsync(new() { Value = true });

        // Assert
        IsDirty(cut).ShouldBeTrue();
        cut.FindAll(SaveButton).Count.ShouldBe(1);
    }

    [Theory(DisplayName = "Undoing a tick, by hand or with the button, should leave nothing unsaved")]
    [InlineData(true, TestDisplayName = "Undo button")]
    [InlineData(false, TestDisplayName = "Tick put back")]
    public async Task Undo_ShouldClearTheChange(bool useButton)
    {
        // Arrange
        var cut = await OpenRowAsync();
        await cut.Find(Tick).ChangeAsync(new() { Value = true });

        // Act
        if (useButton)
        {
            await cut.Find(UndoButton).ClickAsync(new MouseEventArgs());
        }
        else
        {
            await cut.Find(Tick).ChangeAsync(new() { Value = false });
        }

        // Assert
        IsDirty(cut).ShouldBeFalse();
        cut.FindAll(SaveButton).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Save should send the changed tournaments, read the new figures and leave nothing unsaved")]
    public async Task Save_ShouldSendAndReload()
    {
        // Arrange
        SetupSave(HttpStatusCode.NoContent);
        var cut = await OpenRowAsync();
        await cut.Find(Tick).ChangeAsync(new() { Value = true });
        var reads = _host.SourceCalls.Count;

        // Act
        await cut.Find(SaveButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => _host.SourceCalls.Count.ShouldBe(reads + 1));
        _saved.ShouldHaveSingleItem().Scholarships.Marks.ShouldHaveSingleItem().IsScholarship.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A failed save should say so and keep the ticks")]
    public async Task Save_ShouldKeepTicks_WhenItFails()
    {
        // Arrange
        SetupSave(HttpStatusCode.InternalServerError);
        var cut = await OpenRowAsync();
        var toasts = _host.Ctx.Services.GetRequiredService<ToastService>();
        await cut.Find(Tick).ChangeAsync(new() { Value = true });

        // Act
        await cut.Find(SaveButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => toasts.Current.ShouldNotBeNull().Title.ShouldBe("Not saved"));
        IsDirty(cut).ShouldBeTrue();
    }
}
