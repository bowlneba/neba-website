using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.CheckTin;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.TinMatching;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.TinMatching.BowlerTaxRecordHost;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class BowlerTaxRecordTests : IDisposable
{
    private BowlerTaxRecordHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<IRenderedComponent<BowlerTaxRecord>> RenderAsync(params TaxProfileResponse[] profiles)
    {
        _host.SetupProfiles(profiles);
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".tax-record"));
        return cut;
    }

    private static List<string> Actions(IRenderedComponent<BowlerTaxRecord> cut)
        => [.. cut.FindAll(".tax-todo button").Select(button => button.TextContent.Trim())];

    [Fact(DisplayName = "The record should show the name, status, tries, retry time, differences, verification and history")]
    public async Task Record_ShouldShowFacts()
    {
        // Arrange
        var profile = Profile(TinStatusValues.ManuallyVerified, NameOwnerValues.Website) with
        {
            TriesLeft = 0,
            CanTryAgainAtUtc = new DateTimeOffset(2026, 12, 9, 15, 0, 0, TimeSpan.Zero),
            Differences = [OwnedFieldValues.LastName],
            Verification = TaxVerificationResponseFactory.Create(byName: "pat@example.com", reason: "Saw the W-9"),
            History = [TaxHistoryResponseFactory.Create(byName: "lee@example.com", reason: "Married")],
        };

        // Act
        var cut = await RenderAsync(profile);

        // Assert
        cut.Markup.ShouldContain("Smith, David");
        cut.Markup.ShouldContain("Manually verified");
        cut.Markup.ShouldContain("0 left");
        cut.Markup.ShouldContain("Dec 9, 2026 3:00 PM");
        cut.Markup.ShouldContain("Last name");
        cut.Markup.ShouldContain("pat@example.com");
        cut.Markup.ShouldContain("Saw the W-9");
        cut.Markup.ShouldContain("Verified manually by lee@example.com");
        cut.Markup.ShouldContain("Married");
    }

    [Fact(DisplayName = "A bowler with no SSN and no history should say both")]
    public async Task Record_ShouldSayNoSsnAndNoHistory()
    {
        // Arrange
        var profile = Profile(TinStatusValues.NoSsn);

        // Act
        var cut = await RenderAsync(profile);

        // Assert
        cut.Markup.ShouldContain("No SSN is on file. Add it in the Software.");
        cut.Markup.ShouldContain("No one has verified, renamed or returned this bowler.");
    }

    [Theory(DisplayName = "The actions should follow the status and who owns the name")]
    [InlineData(TinStatusValues.NoSsn, NameOwnerValues.Software, "", TestDisplayName = "No SSN")]
    [InlineData(TinStatusValues.Pending, NameOwnerValues.Website, "", TestDisplayName = "Pending")]
    [InlineData(TinStatusValues.Unverified, NameOwnerValues.Software, "Check with the IRS|Change name", TestDisplayName = "Unverified")]
    [InlineData(TinStatusValues.Unverified, NameOwnerValues.Website, "Check with the IRS|Change name|Use the Software's record", TestDisplayName = "Unverified, website-owned")]
    [InlineData(TinStatusValues.Failed, NameOwnerValues.Software, "Check again|Mark as verified|Change name|Fetch from Software again", TestDisplayName = "Failed")]
    [InlineData(TinStatusValues.Failed, NameOwnerValues.Website, "Check again|Mark as verified|Change name|Use the Software's record", TestDisplayName = "Failed, website-owned")]
    [InlineData(TinStatusValues.Unverified, NameOwnerValues.WebsiteName, "Check with the IRS|Change name|Use the Software's record", TestDisplayName = "Unverified, name held")]
    [InlineData(TinStatusValues.Verified, NameOwnerValues.Website, "Change name|Use the Software's record", TestDisplayName = "Verified")]
    [InlineData(TinStatusValues.ManuallyVerified, NameOwnerValues.Website, "Change name|Use the Software's record", TestDisplayName = "Manually verified")]
    public async Task Record_ShouldOfferActions(string status, string owner, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expected);
        var profile = Profile(status, owner);

        // Act
        var cut = await RenderAsync(profile);

        // Assert
        Actions(cut).ShouldBe(expected.Split('|', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact(DisplayName = "Without Tax.VerifyTin the record should offer no action")]
    public async Task Record_ShouldOfferNothing_WithoutVerifyPermission()
    {
        // Arrange
        _host.Dispose();
        _host = new(canVerify: false);

        // Act
        var cut = await RenderAsync(Profile(TinStatusValues.Failed, NameOwnerValues.Website));

        // Assert
        Actions(cut).ShouldBeEmpty();
    }

    [Theory(DisplayName = "Common causes should show only for a failed pair")]
    [InlineData(TinStatusValues.Failed, true, TestDisplayName = "Failed")]
    [InlineData(TinStatusValues.Unverified, false, TestDisplayName = "Unverified")]
    public async Task Record_ShouldShowCommonCauses_WhenFailed(string status, bool expected)
    {
        // Arrange
        var profile = Profile(status) with { LastErrorCode = TinCheckCodeValues.NoCredit };

        // Act
        var cut = await RenderAsync(profile);

        // Assert
        cut.Markup.Contains("Common causes", StringComparison.Ordinal).ShouldBe(expected);
        cut.Markup.ShouldContain("for lack of credit");
    }

    [Fact(DisplayName = "With no tries left, Check should be blocked and say when")]
    public async Task Check_ShouldBeBlocked_WithNoTriesLeft()
    {
        // Arrange
        var profile = Profile(TinStatusValues.Failed) with
        {
            TriesLeft = 0,
            CanTryAgainAtUtc = new DateTimeOffset(2026, 12, 9, 15, 0, 0, TimeSpan.Zero),
        };
        var cut = await RenderAsync(profile);

        // Act
        await ClickAsync(cut, "Check again");

        // Assert
        Button(cut, "Check again").GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldBe("No tries left. You can try again Dec 9, 2026 3:00 PM.");
    }

    [Fact(DisplayName = "With no Software record, going back to it should be blocked with the reason")]
    public async Task Return_ShouldBeBlocked_WithNoSoftwareRecord()
    {
        // Arrange
        var profile = Profile(TinStatusValues.Failed) with { HasSoftwareRecord = false };

        // Act
        var cut = await RenderAsync(profile);

        // Assert
        Button(cut, "Fetch from Software again").GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldBe("This bowler has no record in the Software.");
    }

    [Fact(DisplayName = "Check should send once however often it is clicked, then reload")]
    public async Task Check_ShouldSendOnce_ThenReload()
    {
        // Arrange
        var reply = new TaskCompletionSource<IApiResponse<TinCheckResponse>>();
        _host.Api.Setup(x => x.CheckTinAsync(BowlerId, It.IsAny<CancellationToken>())).Returns(reply.Task);
        var cut = await RenderAsync(Profile(TinStatusValues.Unverified), Profile(TinStatusValues.Verified));

        // Act
        var first = Button(cut, "Check with the IRS").ClickAsync(new());
        var busy = Button(cut, "Check with the IRS").GetAttribute("aria-busy");
        await ClickAsync(cut, "Check with the IRS");
        reply.SetResult(_host.Responses.Ok(TinCheckResponseFactory.Create(status: TinStatusValues.Verified)));
        await first;

        // Assert
        busy.ShouldBe("true");
        _host.Api.Verify(x => x.CheckTinAsync(BowlerId, It.IsAny<CancellationToken>()), Times.Once);
        _host.ProfileCalls.ShouldBe(2);
        _host.Toasts.Current.ShouldNotBeNull().Message.ShouldBe("TaxBandits matched the name and SSN. Verified.");
    }

    [Fact(DisplayName = "A refused check should show the reason and reload")]
    public async Task Check_ShouldShowReason_WhenRefused()
    {
        // Arrange
        _host.Api.Setup(x => x.CheckTinAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(await _host.Responses.ProblemAsync<TinCheckResponse>(HttpStatusCode.Conflict, "A check is already waiting."));
        var cut = await RenderAsync(Profile(TinStatusValues.Unverified));

        // Act
        await ClickAsync(cut, "Check with the IRS");

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain("A check is already waiting.");
        _host.ProfileCalls.ShouldBe(2);
    }

    [Theory(DisplayName = "A missing bowler or a bad id should read as not found")]
    [InlineData(HttpStatusCode.NotFound, TestDisplayName = "404")]
    [InlineData(HttpStatusCode.BadRequest, TestDisplayName = "400")]
    public async Task Load_ShouldShowNotFound(HttpStatusCode status)
    {
        // Arrange
        var response = status == HttpStatusCode.NotFound
            ? _host.Responses.Failed<TaxProfileResponse>(status)
            : await _host.Responses.ProblemAsync<TaxProfileResponse>(status, "Bad id.");
        _host.Api.Setup(x => x.GetTaxProfileAsync(BowlerId, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Bowler not found."));
    }

    [Fact(DisplayName = "Another load error should show an alert whose Try again loads the record")]
    public async Task Load_ShouldOfferTryAgain_WhenItFails()
    {
        // Arrange
        _host.Api.SetupSequence(x => x.GetTaxProfileAsync(BowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<TaxProfileResponse>(HttpStatusCode.InternalServerError))
            .ReturnsAsync(_host.Responses.Ok(Profile(TinStatusValues.Unverified)));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("This tax record could not be loaded."));

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tax-record"));
    }
}