using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Contracts.TaxReporting.VerifyTinManually;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management.TaxReporting.TinMatching;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.TinMatching.BowlerTaxRecordHost;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class BowlerTaxRecordActionTests : IDisposable
{
    private readonly BowlerTaxRecordHost _host = new();
    private readonly List<object> _sent = [];

    public void Dispose() => _host.Dispose();

    // Answers each write with the next response, then repeats the last, and records the request.
    private void SetupWrites(params IApiResponse[] responses)
    {
        var queue = new Queue<IApiResponse>(responses);

        Task<IApiResponse> Answer(object request)
        {
            _sent.Add(request);
            return Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
        }

        _host.Api.Setup(x => x.VerifyTinManuallyAsync(BowlerId, It.IsAny<VerifyTinManuallyRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, VerifyTinManuallyRequest request, CancellationToken _) => Answer(request));
        _host.Api.Setup(x => x.ChangeLegalNameAsync(BowlerId, It.IsAny<ChangeLegalNameRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, ChangeLegalNameRequest request, CancellationToken _) => Answer(request));
        _host.Api.Setup(x => x.ReturnToSoftwareAsync(BowlerId, It.IsAny<ReturnToSoftwareRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, ReturnToSoftwareRequest request, CancellationToken _) => Answer(request));
    }

    private async Task<IRenderedComponent<BowlerTaxRecord>> OpenAsync(string button)
    {
        // Failed and website-owned offers all three.
        _host.SetupProfiles(Profile(TinStatusValues.Failed, NameOwnerValues.Website));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, button));
        await ClickAsync(cut, button);
        return cut;
    }

    private static bool IsDirty(IRenderedComponent<BowlerTaxRecord> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    private static async Task EnterCodeAsync(IRenderedComponent<BowlerTaxRecord> cut)
    {
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.Find("#two-factor-code").InputAsync(new() { Value = "123456" });
        await gate.Find("form").SubmitAsync();
    }

    [Theory(DisplayName = "Typing should mark the page dirty, and confirmed cancel should clear it")]
    [InlineData("Mark as verified", "#tax-reason", TestDisplayName = "Mark as verified")]
    [InlineData("Change legal name", "#tax-last", TestDisplayName = "Change legal name")]
    [InlineData("Use the Software's record", "#tax-reason", TestDisplayName = "Use the Software's record")]
    public async Task Typing_ShouldMarkDirty_WhenFieldChanges(string button, string field)
    {
        // Arrange
        var cut = await OpenAsync(button);
        IsDirty(cut).ShouldBeFalse();

        // Act
        await cut.Find(field).ChangeAsync(new() { Value = "Typed" });
        var dirtyAfterTyping = IsDirty(cut);
        await ClickAsync(cut, "Cancel");
        await ClickAsync(cut, "Discard");

        // Assert
        dirtyAfterTyping.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
        cut.FindAll("form").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Choosing a suffix should mark the page dirty")]
    public async Task Suffix_ShouldMarkDirty_WhenChanged()
    {
        // Arrange
        var cut = await OpenAsync("Change legal name");

        // Act
        await cut.Find("#tax-suffix").ChangeAsync(new() { Value = "Jr." });

        // Assert
        IsDirty(cut).ShouldBeTrue();
    }

    [Theory(DisplayName = "After a good code the same request should run once more and the form should close clean")]
    [InlineData("Mark as verified", TestDisplayName = "Mark as verified")]
    [InlineData("Change legal name", TestDisplayName = "Change legal name")]
    [InlineData("Use the Software's record", TestDisplayName = "Use the Software's record")]
    public async Task Save_ShouldSendSameRequestAgain_WhenCodeIsAccepted(string button)
    {
        // Arrange
        SetupWrites(await RecentCodeRefusalAsync(), _host.Responses.Accepted());
        _host.SetupCodePrompt();
        var cut = await OpenAsync(button);
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        var save = cut.Find("form").SubmitAsync();
        await EnterCodeAsync(cut);
        await save;

        // Assert
        _sent.Count.ShouldBe(2);
        _sent[1].ShouldBeSameAs(_sent[0]);
        cut.FindAll("#tax-reason").ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Theory(DisplayName = "Cancelling the code prompt should keep the input and show the refusal without a toast")]
    [InlineData("Mark as verified", TestDisplayName = "Mark as verified")]
    [InlineData("Change legal name", TestDisplayName = "Change legal name")]
    [InlineData("Use the Software's record", TestDisplayName = "Use the Software's record")]
    public async Task Cancel_ShouldKeepInput_WhenPromptIsClosed(string button)
    {
        // Arrange
        SetupWrites(await RecentCodeRefusalAsync());
        _host.SetupCodePrompt();
        var cut = await OpenAsync(button);
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Keep me" });

        // Act
        var save = cut.Find("form").SubmitAsync();
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.FindAll("button").Single(b => b.TextContent.Trim() == "Cancel").ClickAsync(new());
        await save;

        // Assert
        cut.Find("#tax-reason").GetAttribute("value").ShouldBe("Keep me");
        cut.Find("[role=alert]").TextContent.ShouldContain("recent two-factor code");
        IsDirty(cut).ShouldBeTrue();
        _host.Toasts.Current.ShouldBeNull();
        _sent.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A rename should send the names, the reason and the version, with blank parts as null")]
    public async Task Rename_ShouldSendWhatWasTyped()
    {
        // Arrange
        SetupWrites(_host.Responses.Accepted());
        var cut = await OpenAsync("Change legal name");
        await cut.Find("#tax-first").ChangeAsync(new() { Value = "Dave" });
        await cut.Find("#tax-middle").ChangeAsync(new() { Value = "  " });
        await cut.Find("#tax-last").ChangeAsync(new() { Value = "Jones" });
        await cut.Find("#tax-suffix").ChangeAsync(new() { Value = "" });
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Married" });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var sent = _sent.ShouldHaveSingleItem().ShouldBeOfType<ChangeLegalNameRequest>().LegalName;
        sent.FirstName.ShouldBe("Dave");
        sent.MiddleName.ShouldBeNull();
        sent.LastName.ShouldBe("Jones");
        sent.Suffix.ShouldBeNull();
        sent.Reason.ShouldBe("Married");
        sent.Version.ShouldBe(3u);
    }

    [Fact(DisplayName = "A return should name the Software, the reason and the version")]
    public async Task Return_ShouldSendOwnerReasonAndVersion()
    {
        // Arrange
        SetupWrites(_host.Responses.Accepted());
        var cut = await OpenAsync("Use the Software's record");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Wrong bowler" });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var sent = _sent.ShouldHaveSingleItem().ShouldBeOfType<ReturnToSoftwareRequest>().NameOwner;
        sent.Owner.ShouldBe(NameOwnerValues.Software);
        sent.Reason.ShouldBe("Wrong bowler");
        sent.Version.ShouldBe(3u);
    }

    [Fact(DisplayName = "A save that finds no bowler should close the form and say not found")]
    public async Task Save_ShouldShowNotFound_WhenBowlerIsGone()
    {
        // Arrange
        SetupWrites(_host.Responses.FailedWrite(System.Net.HttpStatusCode.NotFound));
        var cut = await OpenAsync("Mark as verified");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.FindAll("form").ShouldBeEmpty();
        cut.Markup.ShouldContain("Bowler not found.");
    }

    [Fact(DisplayName = "Moving to another bowler should close the open form and load that record")]
    public async Task Form_ShouldClose_WhenBowlerChanges()
    {
        // Arrange
        const string other = "01JSTX9999999999999999999Z";
        var cut = await OpenAsync("Mark as verified");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });
        _host.Api.Setup(x => x.GetTaxProfileAsync(other, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(Profile(TinStatusValues.Unverified) with { BowlerId = other }));

        // Act
        await cut.InvokeAsync(() => cut.Instance.SetParametersAsync(Microsoft.AspNetCore.Components.ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(BowlerTaxRecord.BowlerId)] = other })));

        // Assert
        await cut.WaitForAssertionAsync(() => Button(cut, "Check with the IRS"));
        cut.FindAll("form").ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A version conflict should reload, keep the input and send the new version next time")]
    public async Task Save_ShouldUseNewVersion_WhenFirstSaveConflicts()
    {
        // Arrange
        SetupWrites(
            await _host.Responses.ProblemWriteAsync(System.Net.HttpStatusCode.Conflict, "The record changed."),
            _host.Responses.Accepted());
        _host.SetupProfiles(
            Profile(TinStatusValues.Failed, version: 3),
            Profile(TinStatusValues.Failed, version: 4));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Mark as verified"));
        await ClickAsync(cut, "Mark as verified");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        await cut.Find("form").SubmitAsync();
        var notice = cut.Find("[role=alert]").TextContent;
        await cut.Find("form").SubmitAsync();

        // Assert
        notice.ShouldContain("The record changed.");
        _sent.Cast<VerifyTinManuallyRequest>().Select(r => r.Verification.Version).ShouldBe([3u, 4u]);
    }

    [Theory(DisplayName = "An empty or over-long reason should send nothing")]
    [InlineData("Mark as verified", 0, TestDisplayName = "Mark as verified, empty")]
    [InlineData("Mark as verified", 501, TestDisplayName = "Mark as verified, too long")]
    [InlineData("Change legal name", 0, TestDisplayName = "Change legal name, empty")]
    [InlineData("Change legal name", 501, TestDisplayName = "Change legal name, too long")]
    [InlineData("Use the Software's record", 0, TestDisplayName = "Use the Software's record, empty")]
    [InlineData("Use the Software's record", 501, TestDisplayName = "Use the Software's record, too long")]
    public async Task Save_ShouldSendNothing_WhenReasonIsBad(string button, int length)
    {
        // Arrange
        var cut = await OpenAsync(button);
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = new string('a', length) });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _sent.ShouldBeEmpty();
        cut.Find("#tax-reason-error").TextContent.ShouldContain("reason");
    }

    [Fact(DisplayName = "Change legal name should start from the current names and require them")]
    public async Task Rename_ShouldStartFromCurrentNames_AndRequireThem()
    {
        // Arrange
        var cut = await OpenAsync("Change legal name");
        var first = cut.Find("#tax-first").GetAttribute("value");
        var last = cut.Find("#tax-last").GetAttribute("value");
        await cut.Find("#tax-first").ChangeAsync(new() { Value = "" });
        await cut.Find("#tax-last").ChangeAsync(new() { Value = new string('a', 64) });
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Married" });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        first.ShouldBe("David");
        last.ShouldBe("Smith");
        _sent.ShouldBeEmpty();
        cut.Find("#tax-first-error").TextContent.ShouldContain("A first name is required.");
        cut.Find("#tax-last-error").TextContent.ShouldContain("63 characters or fewer");
    }

    [Theory(DisplayName = "A saved action should say what happened")]
    [InlineData("Mark as verified", "Marked as verified.", TestDisplayName = "Mark as verified")]
    [InlineData("Change legal name", "Name changed. Check the new name.", TestDisplayName = "Change legal name")]
    [InlineData("Use the Software's record", "The website is fetching the Software's record. Reload in a moment.", TestDisplayName = "Use the Software's record")]
    public async Task Save_ShouldToast_WhenSaved(string button, string message)
    {
        // Arrange
        SetupWrites(_host.Responses.Accepted());
        var cut = await OpenAsync(button);
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _host.Toasts.Current.ShouldNotBeNull().Message.ShouldBe(message);
    }

    [Theory(DisplayName = "A refusal the action survives should keep the form and show the reason")]
    [InlineData(System.Net.HttpStatusCode.UnprocessableEntity, "The legal name is unchanged.", TestDisplayName = "Unprocessable")]
    [InlineData(System.Net.HttpStatusCode.Conflict, "This bowler has no record in the Software.", TestDisplayName = "Conflict")]
    public async Task Save_ShouldKeepForm_WhenRefused(System.Net.HttpStatusCode status, string reason)
    {
        // Arrange
        SetupWrites(await _host.Responses.ProblemWriteAsync(status, reason));
        var cut = await OpenAsync("Change legal name");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain(reason);
        cut.FindAll("#tax-reason").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A conflict that removes the action should close the form and keep the message")]
    public async Task Save_ShouldCloseForm_WhenConflictRemovesTheAction()
    {
        // Arrange
        SetupWrites(await _host.Responses.ProblemWriteAsync(System.Net.HttpStatusCode.Conflict, "A check is waiting."));
        _host.SetupProfiles(Profile(TinStatusValues.Failed), Profile(TinStatusValues.Pending));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => Button(cut, "Mark as verified"));
        await ClickAsync(cut, "Mark as verified");
        await cut.Find("#tax-reason").ChangeAsync(new() { Value = "Checked." });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.FindAll("form").ShouldBeEmpty();
        cut.Find("[role=alert]").TextContent.ShouldContain("A check is waiting.");
    }
}