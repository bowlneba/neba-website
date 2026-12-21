using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.TaxReporting.Filing;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPageTests : IDisposable
{
    private readonly List<TaxFilingHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxFilingHost Host(bool canFile = true, bool canViewAddresses = true)
    {
        var host = new TaxFilingHost(canFile, canViewAddresses);
        _hosts.Add(host);
        return host;
    }

    private static string Body(IRenderedComponent<TaxFilingPage> cut) => cut.Find(".tf").TextContent;

    private static string SelectedStage(IRenderedComponent<TaxFilingPage> cut)
        => cut.Find("[role=tab][aria-selected=true] b").TextContent;

    private static Task OpenStageAsync(IRenderedComponent<TaxFilingPage> cut, int stage)
        => cut.Find("#filing-tab-" + stage).ClickAsync(new());

    [Fact(DisplayName = "With no year in the address the page should open the default year")]
    public void Render_ShouldLoadDefaultYear_WhenNoYearGiven()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        host.Render(query: "");

        // Assert
        host.ReviewYears.ShouldBe([2026]);
    }

    [Fact(DisplayName = "A year outside the tax years should say so and ask the API nothing about it")]
    public void Render_ShouldRefuseYear_WhenOutOfRange()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render("?year=1999");

        // Assert
        Body(cut).ShouldContain("There is no tax year 1999.");
        cut.Find(".tf a").GetAttribute("href").ShouldBe("/management/tax/filing");
        host.ReviewYears.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed load should offer to try again")]
    public async Task Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        var host = Host();
        host.SetupReviewAnswers(
            host.Responses.Failed<FilingReviewResponse>(HttpStatusCode.InternalServerError),
            host.Responses.Ok(Review(candidates: [Candidate()])));
        var cut = host.Render();
        Body(cut).ShouldContain("The filing page did not load");

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        Body(cut).ShouldContain("Smith, Pat");
        Body(cut).ShouldNotContain("The filing page did not load");
    }

    [Fact(DisplayName = "A year with nobody to file should say so")]
    public void Render_ShouldSayNobody_WhenReviewIsEmpty()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review());

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain("Nobody needs a 1099 for 2026");
        cut.FindAll("[role=tab]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The deadlines should show mail, send and IRS dates")]
    public void Render_ShouldShowDeadlines()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("ol.dates b").Select(date => date.TextContent)
            .ShouldBe(["Jan 25, 2027", "Jan 31, 2027, 10:00 AM EST", "Mar 31, 2027"]);
    }

    [Theory(DisplayName = "The page should open on the stage that has work")]
    [InlineData("candidates", "Prepare", TestDisplayName = "Candidates")]
    [InlineData("drafts", "Check and file", TestDisplayName = "Drafts")]
    [InlineData("sent", "Follow up", TestDisplayName = "Sent, nothing ready")]
    [InlineData("sentAndCandidates", "Prepare", TestDisplayName = "Sent and candidates")]
    public void Render_ShouldOpenStageWithWork(string data, string expected)
    {
        // Arrange
        var host = Host();
        var filed = Return(TaxReturnStatusValues.Filed, Lee, "Lane, Lee");
        host.SetupReviews(data switch
        {
            "candidates" => Review(candidates: [Candidate()]),
            "drafts" => Review(candidates: [Candidate()], returns: [Return(TaxReturnStatusValues.Prepared, Lee, "Lane, Lee")]),
            "sent" => Review(returns: [filed]),
            _ => Review(candidates: [Candidate()], returns: [filed]),
        });

        // Act
        var cut = host.Render();

        // Assert
        SelectedStage(cut).ShouldBe(expected);
    }

    [Fact(DisplayName = "Each stage card should show its counts")]
    public void Render_ShouldShowStageCounts()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            candidates: [Candidate()],
            blocked: [Candidate(Lee, "Lane, Lee", blockReasons: [FilingBlockReasonValues.NoSsn])],
            leftOut: [LeftOut(LeftOutReasonValues.Deceased)],
            returns: [Return(TaxReturnStatusValues.Rejected)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("[role=tab] .summary").Select(summary => summary.TextContent)
            .ShouldBe(["1 ready (1 failed), 1 blocked, 1 left out", "No drafts", "Nothing sent"]);
    }

    [Theory(DisplayName = "A blocked bowler should show why and link to where it is fixed, in a new tab")]
    [InlineData(FilingBlockReasonValues.NoSsn, "No SSN on file", false, TestDisplayName = "No SSN")]
    [InlineData(FilingBlockReasonValues.TinNotVerified, "SSN is not verified", false, TestDisplayName = "Unverified SSN")]
    [InlineData(FilingBlockReasonValues.NoAddress, "No mailing address", true, TestDisplayName = "No address")]
    [InlineData(FilingBlockReasonValues.NameTooLong, "A first or last name is over 20 characters", false, TestDisplayName = "Long name")]
    [InlineData(FilingBlockReasonValues.NameNotSendable, "The name has characters TaxBandits does not take", false, TestDisplayName = "Characters")]
    [InlineData(FilingBlockReasonValues.AddressTooLong, "The street or city is too long", true, TestDisplayName = "Long address")]
    [InlineData(FilingBlockReasonValues.SharedSsn, "SSN is shared with another bowler", false, TestDisplayName = "Shared SSN")]
    public void Blocked_ShouldShowReasonAndFixLink(string reason, string text, bool isAddress)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(blocked: [Candidate(blockReasons: [reason])]));

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain(text + ".");
        var link = cut.Find("tbody a[target=_blank]");
        link.TextContent.ShouldStartWith(isAddress ? "Fix address" : "Tax record");
        link.GetAttribute("href").ShouldBe(isAddress
            ? BowlerAddressesModule.Href(bowlerId: Pat)
            : TaxFilingModule.TaxRecordHref(Pat, Year, TaxFormValues.Misc1099));
    }

    [Theory(DisplayName = "A refused bowler should link to the page that fixes the refused field")]
    [InlineData("ZipCd", true, true, TestDisplayName = "Address field")]
    [InlineData("ZipCd", false, false, TestDisplayName = "Address field without the permission")]
    [InlineData("FirstNm", true, false, TestDisplayName = "Name field")]
    public void Prepare_ShouldLinkToTheFix_WhenRefused(string field, bool canViewAddresses, bool isAddress)
    {
        // Arrange
        var host = Host(canViewAddresses: canViewAddresses);
        host.SetupReviews(Review(
            candidates: [Candidate()],
            returns: [Return(TaxReturnStatusValues.Error) with { ErrorCode = "F00-1", ErrorField = field }]));

        // Act
        var cut = host.Render();

        // Assert
        var link = cut.Find("tbody a[target=_blank]");
        link.TextContent.ShouldStartWith(isAddress ? "Fix address" : "Tax record");
        link.GetAttribute("href").ShouldBe(isAddress
            ? BowlerAddressesModule.Href(bowlerId: Pat)
            : TaxFilingModule.TaxRecordHref(Pat, Year, TaxFormValues.Misc1099));
    }

    [Fact(DisplayName = "Without the address permission an address problem should have no fix link")]
    public void Blocked_ShouldHideAddressLink_WithoutPermission()
    {
        // Arrange
        var host = Host(canViewAddresses: false);
        host.SetupReviews(Review(blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoAddress])]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("tbody a[target=_blank]").ShouldBeEmpty();
    }

    [Theory(DisplayName = "A left-out bowler should be listed with the reason")]
    [InlineData(LeftOutReasonValues.Deceased, "Deceased", TestDisplayName = "Deceased")]
    [InlineData(LeftOutReasonValues.OutsideUnitedStates, "Address outside the US", TestDisplayName = "Outside the US")]
    public void LeftOut_ShouldShowReason(string reason, string text)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(leftOut: [LeftOut(reason)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find("details summary").TextContent.ShouldBe("1 bowler is left out");
        cut.Find("details li").TextContent.ShouldContain("$2,100.00: " + text);
    }

    [Fact(DisplayName = "A viewer should not be told a needed reason is not needed")]
    public async Task ViewOnly_ShouldSayReasonIsNeeded()
    {
        // Arrange
        var host = Host(canFile: false);
        host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 1);

        // Assert
        cut.Find("[role=tabpanel] .reason-cell:not(th)").TextContent.Trim().ShouldBe("Needed to prepare");
    }

    [Fact(DisplayName = "A failed bowler who is now blocked should still count as failed")]
    public void PrepareCard_ShouldCountFailed_WhenBlocked()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoSsn])],
            returns: [Return(TaxReturnStatusValues.Rejected)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find("#filing-tab-1").TextContent.ShouldContain("1 failed");
    }

    [Fact(DisplayName = "Only the chosen stage should be in the tab order")]
    public async Task Stages_ShouldKeepOneTabStop()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        cut.FindAll("[role=tab]").Select(tab => tab.GetAttribute("tabindex")).ShouldBe(["-1", "-1", "0"]);
    }

    [Theory(DisplayName = "Prepare should say why it is off and send nothing")]
    [InlineData("notReady", "2026 is not ready to file.", TestDisplayName = "Not ready")]
    [InlineData("beforeJanuary", "Preparing opens January 1.", TestDisplayName = "Before January")]
    [InlineData("running", "Wait for the current action to finish.", TestDisplayName = "Running")]
    [InlineData("nobody", "There is no one to prepare.", TestDisplayName = "Nothing to prepare")]
    public async Task Prepare_ShouldBeBlocked_WithReason(string state, string reason)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(state switch
        {
            "notReady" => Review(candidates: [Candidate()], isReady: false),
            "beforeJanuary" => Review(candidates: [Candidate()], isPrepareOpen: false),
            "running" => Review(
                candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            _ => Review(blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoSsn])]),
        });
        var cut = host.Render();
        var button = cut.Find(".blockable button");

        // Act
        await button.ClickAsync(new());

        // Assert
        cut.Find(".blockable-reason").TextContent.ShouldBe(reason);
        cut.Find(".blockable button").GetAttribute("aria-disabled").ShouldBe("true");
        host.Api.Verify(
            x => x.PrepareTaxReturnsAsync(
                It.IsAny<int>(), It.IsAny<string>(),
                It.IsAny<Neba.Api.Contracts.TaxReporting.PrepareTaxReturns.PrepareTaxReturnsRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "A not-ready year should count the failing checks")]
    public void Prepare_ShouldCountFailingChecks_WhenNotReady()
    {
        // Arrange
        var host = Host();
        host.Api.Setup(x => x.GetTaxYearReadinessAsync(Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(host.Responses.Ok(TaxYearReadinessResponseFactory.Create(
                year: Year,
                checks: [ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished)])));
        host.SetupReviews(Review(candidates: [Candidate()], isReady: false));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find(".blockable-reason").TextContent.ShouldBe("2026 is not ready: 1 check fails.");
    }

    [Fact(DisplayName = "An out-of-date draft should turn File off and say what changed")]
    public void File_ShouldBeBlocked_WhenADraftIsOutOfDate()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Prepared) with
            {
                IsOutOfDate = true,
                OutOfDateReasons = [StaleDraftReasonValues.Amount],
                CurrentTotalAmount = 2_750m,
            },
        ]));

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain("Amount changed: now $2,750.00");
        cut.Find(".blockable-reason").TextContent.ShouldBe("1 draft is out of date. Discard it and prepare again.");
    }

    [Fact(DisplayName = "A rejected bowler should appear once, in Prepare, and an errored one not ready again in Follow up")]
    public async Task Rejected_ShouldAppearOnce()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            candidates: [Candidate()],
            returns:
            [
                Return(TaxReturnStatusValues.Rejected) with { ErrorCode = "F00-1", ErrorField = "TIN" },
                Return(TaxReturnStatusValues.Error, Lee, "Lane, Lee", "01JSTR00000000000000000002"),
            ]));
        var cut = host.Render();
        var prepare = cut.Find("[role=tabpanel]").TextContent;
        var recordLink = cut.FindAll("tbody a[target=_blank]").Single().GetAttribute("href");

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        prepare.ShouldContain("Rejected: the IRS did not accept the SSN (F00-1).");
        recordLink.ShouldBe(TaxFilingModule.TaxRecordHref(Pat, Year, TaxFormValues.Misc1099));
        var sent = cut.Find("[role=tabpanel] tbody").TextContent;
        sent.ShouldContain("Lane, Lee");
        sent.ShouldNotContain("Smith, Pat");
    }

    [Fact(DisplayName = "A viewer should see the data and no actions")]
    public async Task ViewOnly_ShouldShowNoActions()
    {
        // Arrange
        var host = Host(canFile: false);
        host.SetupReviews(Review(
            candidates: [Candidate(needsReason: true, verifyFirst: true)],
            blocked: [Candidate(Lee, "Lane, Lee", blockReasons: [FilingBlockReasonValues.NoSsn])],
            returns:
            [
                Return(TaxReturnStatusValues.Prepared, Sam, "Stone, Sam"),
                Return(TaxReturnStatusValues.Filed, "01JSTX00000000000000000004", "Fay, Finn", "01JSTR00000000000000000002")
                    with { CanOrderMail = true, NeedsCorrection = true },
            ]));
        var cut = host.Render();
        List<string> buttons = [];
        var inputs = 0;

        // Act
        foreach (var stage in new[] { 1, 2, 3 })
        {
            await OpenStageAsync(cut, stage);
            buttons.AddRange(cut.FindAll("[role=tabpanel] button").Select(button => button.TextContent.Trim()));
            inputs += cut.FindAll("[role=tabpanel] input").Count;
        }

        // Assert
        buttons.ShouldBeEmpty();
        inputs.ShouldBe(0);
        cut.Find("[role=tabpanel]").TextContent.ShouldContain("Fay, Finn");
    }

    [Fact(DisplayName = "Sent should say why Discard is off while a filing runs")]
    public async Task Sent_ShouldSayWhy_WhenRunning()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            returns: [Return(TaxReturnStatusValues.Error)],
            latest: LatestFilingResponseFactory.Create() with { State = TaxFilingStateValues.Running }));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        cut.Find("[role=tabpanel]").TextContent.ShouldContain("Wait for the current action to finish.");
    }

    [Fact(DisplayName = "Each sent status should offer only its own actions")]
    public void Sent_ShouldOfferActionsByRow()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Filed) with { CanOrderMail = true },
            Return(TaxReturnStatusValues.Accepted, Lee, "Lane, Lee", "01JSTR00000000000000000002") with { NeedsCorrection = true },
            Return(TaxReturnStatusValues.Filing, Sam, "Stone, Sam", "01JSTR00000000000000000003"),
            Return(TaxReturnStatusValues.Error, "01JSTX00000000000000000004", "Fay, Finn", "01JSTR00000000000000000004")
                with { CanDiscard = true },
        ]));

        // Act
        var cut = host.Render();

        // Assert
        var rows = cut.FindAll("[role=tabpanel] tbody tr").Select(row => string.Join(
            ",", row.QuerySelectorAll("button, td.tf-acts a").Select(action => action.TextContent.Trim())));
        rows.ShouldBe(["Mail a copy", "Marked corrected", "", "Tax record,Discard"]);
    }

    private const string Nec = TaxFormValues.Nec1099;

    [Fact(DisplayName = "With form 1099-nec in the address the page should read only the NEC review and ask for no readiness")]
    public void Render_ShouldReadOnlyNecReview_WhenFormIsNec()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(candidates: [NecCandidate()], form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        host.ReviewForms.ShouldBe([Nec]);
        host.ReadinessYears.ShouldBeEmpty();
        Body(cut).ShouldContain("Smith, Pat");
        cut.Find(".page-head").TextContent.ShouldContain("1099-NEC for tax year 2026");
    }

    [Theory(DisplayName = "An absent or unknown form should open 1099-MISC")]
    [InlineData("?year=2026", TestDisplayName = "Absent")]
    [InlineData("?year=2026&form=1099-xyz", TestDisplayName = "Unknown")]
    public void Render_ShouldOpenMisc_WhenFormIsAbsentOrUnknown(string query)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        host.Render(query);

        // Assert
        host.ReviewForms.ShouldBe([TaxFormValues.Misc1099]);
        host.ReadinessYears.ShouldBe([2026]);
    }

    [Fact(DisplayName = "The form picker should offer both forms, show the open one, and change the address keeping the year")]
    public async Task FormPicker_ShouldSwitchForm_KeepingYear()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));
        var cut = host.Render();
        var picker = cut.Find("select[aria-label='Form']");

        // Act
        await picker.ChangeAsync(new() { Value = Nec });

        // Assert
        picker.QuerySelectorAll("option").Select(option => option.TextContent).ShouldBe(["1099-MISC", "1099-NEC"]);
        host.Navigation.Uri.ShouldEndWith("/management/tax/filing?year=2026&form=1099-nec");
    }

    [Fact(DisplayName = "Changing the year on the NEC page should keep the form")]
    public async Task YearPicker_ShouldKeepForm_OnNecPage()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(candidates: [NecCandidate()], form: Nec));
        var cut = host.Render("?year=2026&form=1099-nec");

        // Act
        await cut.Find("select[aria-label='Tax year']").ChangeAsync(new() { Value = "2025" });

        // Assert
        host.Navigation.Uri.ShouldEndWith("/management/tax/filing?year=2025&form=1099-nec");
    }

    [Fact(DisplayName = "NEC tables should call the amount column Pay")]
    public void Render_ShouldNameAmountColumnPay_ForNec()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(candidates: [NecCandidate()], form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ShouldContain("Pay");
        cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ShouldNotContain("Total");
    }

    [Fact(DisplayName = "An NEC year whose pay is not complete should say so with a link to Pay and keep Prepare off")]
    public async Task Render_ShouldBlockPrepare_WhenPayIsNotComplete()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(candidates: [NecCandidate()], isReady: false, form: Nec));
        var cut = host.Render("?year=2026&form=1099-nec");

        // Act
        var button = cut.FindAll("button").Single(b => b.TextContent.Trim() == "Prepare 1 return");
        await button.ClickAsync(new());

        // Assert
        Body(cut).ShouldContain("Pay for 2026 is not marked complete. Mark it complete before preparing or filing 1099-NEC returns.");
        cut.Find(".tf a[href='/management/tax/pay?year=2026']").ShouldNotBeNull();
        button.GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldContain("Pay is not marked complete.");
    }

    [Fact(DisplayName = "An NEC year with nobody at the threshold should say so and link to Pay")]
    public void Render_ShouldSayNoPay_WhenNecHasNobody()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        Body(cut).ShouldContain("No pay at or over the threshold for 2026. See Pay.");
        cut.Find(".tf a[href='/management/tax/pay?year=2026']").ShouldNotBeNull();
    }

    [Fact(DisplayName = "The NEC deadline should show as the API gives it, February 1, 2027")]
    public void Render_ShouldShowNecDeadlineFromApi()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(candidates: [NecCandidate()], form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        cut.FindAll("ol.dates b").Select(date => date.TextContent)
            .ShouldBe(["Jan 25, 2027", "Jan 31, 2027, 10:00 AM EST", "Feb 1, 2027"]);
    }

    [Theory(DisplayName = "The NEC header should say whether pay is complete")]
    [InlineData(true, "Pay complete", TestDisplayName = "Complete")]
    [InlineData(false, "Pay not complete", TestDisplayName = "Not complete")]
    public void Header_ShouldShowPayStatus_ForNec(bool isReady, string expected)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(isReady: isReady, form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        cut.FindAll(".mgmt-pill").ShouldContain(pill => pill.TextContent == expected);
    }
}