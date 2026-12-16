using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class FilingCandidateRulesTests
{
    [Theory(DisplayName = "Each missing fact should block with its own reason")]
    [InlineData("noSsn", "noSsn", TestDisplayName = "No SSN")]
    [InlineData("unverified", "tinNotVerified", TestDisplayName = "Not verified")]
    [InlineData("pairChanged", "tinNotVerified", TestDisplayName = "Name or SSN changed")]
    [InlineData("noAddress", "noAddress", TestDisplayName = "No address")]
    [InlineData("longStreet", "addressTooLong", TestDisplayName = "Long street")]
    [InlineData("longUnit", "addressTooLong", TestDisplayName = "Long unit")]
    [InlineData("longName", "nameTooLong", TestDisplayName = "Long name")]
    [InlineData("oddName", "nameNotSendable", TestDisplayName = "Name that cannot be written")]
    [InlineData("sharedSsn", "sharedSsn", TestDisplayName = "Shared SSN")]
    public void BlockReasons_ShouldName(string fault, string expected)
    {
        // Arrange
        var candidate = fault switch
        {
            "noSsn" => FilingCandidateFactory.Create(hasSsnOnFile: false),
            "unverified" => FilingCandidateFactory.Create(tinStatus: TinStatus.Unverified),
            "pairChanged" => FilingCandidateFactory.Create(tinPairChanged: true),
            "noAddress" => FilingCandidateFactory.Create(noAddress: true),
            "longStreet" => FilingCandidateFactory.Create(
                address: AddressFactory.CreateUsAddress(street: new string('s', 47))),
            "longUnit" => FilingCandidateFactory.Create(
                address: AddressFactory.CreateUsAddress(unit: new string('u', 47))),
            "longName" => FilingCandidateFactory.Create(name: RecipientNameFormat.TooLong),
            "oddName" => FilingCandidateFactory.Create(name: RecipientNameFormat.NotSendable),
            _ => FilingCandidateFactory.Create(sharesSsn: true),
        };

        // Act
        var reasons = FilingCandidateRules.BlockReasons(candidate);

        // Assert
        reasons.Select(reason => reason.Name).ShouldBe([expected]);
        FilingCandidateRules.DraftInput(candidate).ShouldBeNull();
    }

    [Fact(DisplayName = "A manually verified bowler with everything on file should not be blocked")]
    public void BlockReasons_ShouldBeEmptyForACompleteCandidate()
    {
        // Arrange
        var candidate = FilingCandidateFactory.Create(tinStatus: TinStatus.ManuallyVerified);

        // Act
        var draft = FilingCandidateRules.DraftInput(candidate);

        // Assert
        FilingCandidateRules.BlockReasons(candidate).ShouldBeEmpty();
        draft.ShouldNotBeNull().SsnHash.ShouldBe(candidate.SsnHash);
    }

    [Theory(DisplayName = "A left-out or under-threshold bowler should have no draft")]
    [InlineData(true, true, TestDisplayName = "Left out")]
    [InlineData(false, false, TestDisplayName = "Under the threshold")]
    public void DraftInput_ShouldBeNull(bool leftOut, bool atOrOver)
    {
        // Arrange
        var candidate = FilingCandidateFactory.Create(isLeftOut: leftOut, isAtOrOverThreshold: atOrOver);

        // Act
        var draft = FilingCandidateRules.DraftInput(candidate);

        // Assert
        draft.ShouldBeNull();
    }

    [Theory(DisplayName = "Only no return, a rejected, discarded or refused one should be open")]
    [InlineData("none", true, TestDisplayName = "None")]
    [InlineData("rejected", true, TestDisplayName = "Rejected")]
    [InlineData("discarded", true, TestDisplayName = "Discarded")]
    [InlineData("error", true, TestDisplayName = "Error")]
    [InlineData("preparing", false, TestDisplayName = "Preparing")]
    [InlineData("prepared", false, TestDisplayName = "Prepared")]
    [InlineData("filing", false, TestDisplayName = "Filing")]
    [InlineData("filed", false, TestDisplayName = "Filed")]
    [InlineData("accepted", false, TestDisplayName = "Accepted")]
    public void IsOpenToPrepare_ShouldFollowStatus(string state, bool open)
    {
        // Arrange
        var latest = state switch
        {
            "none" => null,
            "rejected" => TaxReturnFactory.CreateRejected(),
            "discarded" => TaxReturnFactory.CreatePrepared(),
            "error" => TaxReturnFactory.CreateError(),
            "preparing" => TaxReturnFactory.Create(),
            "prepared" => TaxReturnFactory.CreatePrepared(),
            "filing" => TaxReturnFactory.CreateFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File)),
            "filed" => TaxReturnFactory.CreateFiled(),
            _ => TaxReturnFactory.CreateAccepted(),
        };

        if (state == "discarded")
        {
            latest!.Discard(TaxFilingFactory.Create(kind: TaxFilingKind.Discard), TaxReturnFactory.ValidAt);
        }

        // Act
        var result = FilingCandidateRules.IsOpenToPrepare(latest);

        // Assert
        result.ShouldBe(open);
    }

    [Theory(DisplayName = "A change to any sent value should make a draft out of date")]
    [InlineData("name", "name", TestDisplayName = "Name")]
    [InlineData("address", "address", TestDisplayName = "Address")]
    [InlineData("email", "email", TestDisplayName = "Email")]
    [InlineData("amount", "amount", TestDisplayName = "Amount")]
    [InlineData("ssn", "ssn", TestDisplayName = "SSN")]
    [InlineData("leftOut", "noLongerEligible", TestDisplayName = "No longer to be filed")]
    public void IsDraftStale_ShouldSeeEveryField(string change, string expected)
    {
        // Arrange
        var current = FilingCandidateFactory.Create();
        var draft = TaxReturnFactory.CreatePrepared(draft: FilingCandidateRules.DraftInput(current));
        var changed = change switch
        {
            "name" => current with { Name = RecipientNameFormat.Formatted(RecipientNameFactory.Create("Jane")) },
            "address" => current with { Address = AddressFactory.CreateUsAddress(street: "9 Elm St") },
            "email" => current with { Email = "other@example.com" },
            "amount" => current with { Earnings = YearlyEarningsTotalFactory.Create(3_000m, 0m) },
            "ssn" => current with { SsnHash = "another-hash" },
            _ => current with { IsLeftOut = true },
        };

        // Act
        var reasons = FilingCandidateRules.StaleReasons(draft, changed);

        // Assert
        reasons.Select(reason => reason.Name).ShouldBe([expected]);
        FilingCandidateRules.IsDraftStale(draft, changed).ShouldBeTrue();
        FilingCandidateRules.IsDraftStale(draft, current).ShouldBeFalse();
    }

    [Theory(DisplayName = "Staff should be asked to verify only when a copy is mailed")]
    [InlineData(false, false, "postalOnly", true, TestDisplayName = "Unverified, mailed")]
    [InlineData(false, false, "onlineAccess", false, TestDisplayName = "Unverified, emailed")]
    [InlineData(false, true, "postalOnly", false, TestDisplayName = "Cannot be verified")]
    [InlineData(true, false, "postalOnly", false, TestDisplayName = "Verified")]
    public void AsksToVerifyFirst_ShouldNeedMail(bool verified, bool cannotBeVerified, string delivery, bool expected)
    {
        // Arrange
        var candidate = FilingCandidateFactory.Create(
            address: AddressFactory.CreateUsAddress(coordinates: verified ? AddressFactory.ValidCoordinates : null),
            addressCannotBeVerified: cannotBeVerified);

        // Act
        var asks = FilingCandidateRules.AsksToVerifyFirst(candidate, DeliveryMethod.FromName(delivery));

        // Assert
        asks.ShouldBe(expected);
        FilingCandidateRules.NeedsAddressReason(candidate).ShouldBe(!verified);
    }
}
