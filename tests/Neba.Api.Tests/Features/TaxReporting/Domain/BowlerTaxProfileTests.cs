using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using static Neba.TestFactory.TaxReporting.BowlerTaxProfileFactory;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class BowlerTaxProfileTests
{
    private static ErrorOr<Success> Begin(BowlerTaxProfile profile, TinFingerprint? fingerprint = null, DateTimeOffset? at = null)
        => profile.BeginCheck(fingerprint ?? ValidFingerprint, Guid.NewGuid(), at ?? ValidAt);

    private static BowlerTaxProfile OutOfTries()
    {
        var profile = BowlerTaxProfileFactory.Create();
        profile.BeginCheck(ValidFingerprint, ValidRequestId, ValidAt);
        profile.CapTriesLeft(0);
        profile.ApplyResult(ValidRequestId, ValidFingerprint, TinAnswer.NotMatched, ValidAt);

        return profile;
    }

    private static ErrorOr<Success> VerifyManually(BowlerTaxProfile profile, string reason = ValidReason, TinFingerprint? fingerprint = null)
        => profile.VerifyManually(fingerprint ?? ValidFingerprint, reason, ValidActorId, ValidActorName, ValidAt);

    private static ErrorOr<Success> ChangeName(BowlerTaxProfile profile, TinFingerprint changed, bool legalNameChanged = true)
        => profile.ChangeName(changed, legalNameChanged, ValidReason, ValidActorId, ValidActorName, ValidAt);

    private static ErrorOr<Success> ReturnToSoftware(BowlerTaxProfile profile, int? softwareRecordId = 42)
        => profile.ReturnToSoftware(softwareRecordId, ValidReason, ValidActorId, ValidActorName, ValidAt);

    [Fact(DisplayName = "A new profile should be software owned and unverified with three tries")]
    public void Create_ShouldBeSoftwareOwnedUnverifiedWithThreeTries()
    {
        // Arrange & Act
        var profile = BowlerTaxProfileFactory.Create();

        // Assert
        profile.Owner.ShouldBe(NameOwner.Software);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "Starting a check should set Pending and use one try")]
    public void BeginCheck_ShouldSetPendingAndUseOneTry()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.Create();

        // Act
        var result = profile.BeginCheck(ValidFingerprint, ValidRequestId, ValidAt);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Pending);
        profile.RequestId.ShouldBe(ValidRequestId);
        profile.LastAttemptAtUtc.ShouldBe(ValidAt);
        profile.TriesLeft(ValidAt).ShouldBe(2);
    }

    [Fact(DisplayName = "A check should be refused while one is pending")]
    public void BeginCheck_ShouldRefuse_WhenPending()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var result = Begin(profile);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.CheckPending);
    }

    [Fact(DisplayName = "A check should be refused when verified")]
    public void BeginCheck_ShouldRefuse_WhenVerified()
    {
        // Arrange
        var profile = CreateWebsiteOwned();

        // Act
        var result = Begin(profile);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.AlreadyVerified);
    }

    [Fact(DisplayName = "A check should be refused when verified manually")]
    public void BeginCheck_ShouldRefuse_WhenManuallyVerified()
    {
        // Arrange
        var profile = CreateManuallyVerified();

        // Act
        var result = Begin(profile);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.AlreadyVerified);
    }

    [Fact(DisplayName = "A check with no tries left should be refused with the time to try again")]
    public void BeginCheck_ShouldRefuseWithRetryTime_WhenNoTriesLeft()
    {
        // Arrange
        var profile = OutOfTries();

        // Act
        var result = Begin(profile);

        // Assert
        result.FirstError.Code.ShouldBe("TaxReporting.TinProfile.NoTriesLeft");
        result.FirstError.Metadata.ShouldNotBeNull()["CanTryAgainAtUtc"].ShouldBe(ValidAt + BowlerTaxProfile.RetryWait);
    }

    [Fact(DisplayName = "One try should come back after exactly 96 hours")]
    public void TriesLeft_ShouldBeOne_AtExactlyTheRetryWait()
    {
        // Arrange
        var profile = OutOfTries();
        var retryAt = ValidAt + BowlerTaxProfile.RetryWait;

        // Act
        var justBefore = profile.TriesLeft(retryAt.AddTicks(-1));
        var atRetry = profile.TriesLeft(retryAt);

        // Assert
        justBefore.ShouldBe(0);
        atRetry.ShouldBe(1);
    }

    [Fact(DisplayName = "A new SSN should start over, even while a check is pending")]
    public void BeginCheck_ShouldStartOver_WhenSsnChanged()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var result = Begin(profile, NewSsnFingerprint);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.PairHash.ShouldBe(OtherPairHash);
        profile.SsnHash.ShouldBe(OtherSsnHash);
        profile.AttemptsUsed.ShouldBe((short)1);
        profile.Owner.ShouldBe(NameOwner.Software);
    }

    [Fact(DisplayName = "A new name alone should not bring new tries")]
    public void BeginCheck_ShouldKeepTries_WhenOnlyTheNameChanged()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = Begin(profile, NewNameFingerprint);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.PairHash.ShouldBe(OtherPairHash);
        profile.AttemptsUsed.ShouldBe((short)2);
    }

    [Fact(DisplayName = "A new name should still be refused when the SSN has no tries left")]
    public void BeginCheck_ShouldRefuse_WhenNameChangedAndNoTriesLeft()
    {
        // Arrange
        var profile = OutOfTries();

        // Act
        var result = Begin(profile, NewNameFingerprint);

        // Assert
        result.FirstError.Code.ShouldBe("TaxReporting.TinProfile.NoTriesLeft");
        profile.Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "A submission for another request should be ignored")]
    public void RecordSubmission_ShouldIgnoreAnotherRequest()
    {
        // Arrange
        var profile = CreatePending(submitted: false);

        // Act
        var recorded = profile.RecordSubmission(Guid.NewGuid(), ValidSubmissionId, ValidRecordId);

        // Assert
        recorded.ShouldBeFalse();
        profile.SubmissionId.ShouldBeNull();
    }

    [Theory(DisplayName = "TaxBandits' tries count should only lower ours")]
    [InlineData(-1, 0, TestDisplayName = "Below zero")]
    [InlineData(0, 0, TestDisplayName = "None left")]
    [InlineData(1, 1, TestDisplayName = "Fewer than ours")]
    [InlineData(3, 2, TestDisplayName = "More than ours")]
    [InlineData(9, 2, TestDisplayName = "Above the maximum")]
    public void CapTriesLeft_ShouldOnlyLower(int theirs, int expected)
    {
        // Arrange
        var profile = CreatePending();

        // Act
        profile.CapTriesLeft(theirs);

        // Assert
        profile.TriesLeft(ValidAt).ShouldBe(expected);
    }

    [Fact(DisplayName = "A match should verify and give the website the name")]
    public void ApplyResult_ShouldVerifyAndTakeOwnership_WhenMatched()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var changed = profile.ApplyResult(ValidRequestId, ValidFingerprint, TinAnswer.Matched, ValidAt);

        // Assert
        changed.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Verified);
        profile.Owner.ShouldBe(NameOwner.Website);
        profile.VerifiedAtUtc.ShouldBe(ValidAt);
        profile.VerifiedBy.ShouldBe(BowlerTaxProfile.SystemActorId);
        profile.VerifiedByName.ShouldBe(BowlerTaxProfile.SystemActorName);
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "No match should set Failed and leave the name with the software")]
    public void ApplyResult_ShouldFail_WhenNotMatched()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var changed = profile.ApplyResult(ValidRequestId, ValidFingerprint, TinAnswer.NotMatched, ValidAt);

        // Assert
        changed.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Failed);
        profile.Owner.ShouldBe(NameOwner.Software);
        profile.TriesLeft(ValidAt).ShouldBe(2);
    }

    [Fact(DisplayName = "A canceled request should give the try back")]
    public void ApplyResult_ShouldReturnTry_WhenCanceled()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var changed = profile.ApplyResult(ValidRequestId, ValidFingerprint, TinAnswer.Canceled, ValidAt);

        // Assert
        changed.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.LastErrorCode.ShouldBe(TinCheckCodes.Canceled);
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Theory(DisplayName = "A pending or unknown answer should change nothing")]
    [InlineData(false, TestDisplayName = "Pending")]
    [InlineData(true, TestDisplayName = "Unrecognized")]
    public void ApplyResult_ShouldChangeNothing_WhenPendingOrUnrecognized(bool unrecognized)
    {
        // Arrange
        var profile = CreatePending();
        var answer = unrecognized ? TinAnswer.Unrecognized : TinAnswer.Pending;

        // Act
        var changed = profile.ApplyResult(ValidRequestId, ValidFingerprint, answer, ValidAt);

        // Assert
        changed.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Pending);
    }

    [Fact(DisplayName = "An answer for an older request should be ignored")]
    public void ApplyResult_ShouldIgnoreStaleRequest()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var changed = profile.ApplyResult(Guid.NewGuid(), ValidFingerprint, TinAnswer.Matched, ValidAt);

        // Assert
        changed.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Pending);
    }

    [Fact(DisplayName = "An answer for a name or SSN that has changed should reset the profile")]
    public void ApplyResult_ShouldResetAndReturnFalse_WhenPairChanged()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var changed = profile.ApplyResult(ValidRequestId, NewSsnFingerprint, TinAnswer.Matched, ValidAt);

        // Assert
        changed.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.RequestId.ShouldBeNull();
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "Returning a try should set Unverified and clear the request")]
    public void ReturnTry_ShouldGiveTheTryBack()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var returned = profile.ReturnTry(ValidRequestId, TinCheckCodes.NoCredit);

        // Assert
        returned.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.RequestId.ShouldBeNull();
        profile.SubmissionId.ShouldBeNull();
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "Returning the try of a recheck should leave a failed pair Failed")]
    public void ReturnTry_ShouldRestoreFailed_WhenPairHadFailed()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateFailed();
        profile.BeginCheck(ValidFingerprint, ValidRequestId, ValidAt);

        // Act
        profile.ReturnTry(ValidRequestId, TinCheckCodes.ServiceUnavailable);

        // Assert
        profile.Status.ShouldBe(TinStatus.Failed);
        profile.LastErrorCode.ShouldBe(TinCheckCodes.ServiceUnavailable);
    }

    [Fact(DisplayName = "Returning the try for a changed pair should not carry the old failure over")]
    public void ReturnTry_ShouldSetUnverified_WhenPairChangedSinceTheFailure()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateFailed();
        profile.BeginCheck(NewNameFingerprint, ValidRequestId, ValidAt);

        // Act
        profile.ReturnTry(ValidRequestId, TinCheckCodes.ServiceUnavailable);

        // Assert
        profile.Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "Failing without sending should set Failed and give the try back")]
    public void FailWithoutSending_ShouldFailAndGiveTheTryBack()
    {
        // Arrange
        var profile = CreatePending(submitted: false);

        // Act
        var failed = profile.FailWithoutSending(ValidRequestId, TinCheckCodes.NameNotSendable);

        // Assert
        failed.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Failed);
        profile.LastErrorCode.ShouldBe(TinCheckCodes.NameNotSendable);
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "A pending request should be flagged only once")]
    public void FlagPending_ShouldBeTrueOnlyOnce()
    {
        // Arrange
        var profile = CreatePending();

        // Act
        var first = profile.FlagPending(TinCheckCodes.Overdue);
        var second = profile.FlagPending(TinCheckCodes.UnknownStatus);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        profile.LastErrorCode.ShouldBe(TinCheckCodes.Overdue);
    }

    [Fact(DisplayName = "A profile with no hash or the same hash should not reset")]
    public void ResetIfPairChanged_ShouldBeFalse_WhenNoHashOrSameHash()
    {
        // Arrange
        var unchecked_ = BowlerTaxProfileFactory.Create();
        var verified = CreateWebsiteOwned();

        // Act
        var noHash = unchecked_.ResetIfPairChanged(ValidFingerprint);
        var sameHash = verified.ResetIfPairChanged(ValidFingerprint);

        // Assert
        noHash.ShouldBeFalse();
        sameHash.ShouldBeFalse();
        verified.Status.ShouldBe(TinStatus.Verified);
    }

    [Fact(DisplayName = "A changed pair should clear the verification and keep the owner")]
    public void ResetIfPairChanged_ShouldClearVerification_WhenChanged()
    {
        // Arrange
        var profile = CreateWebsiteOwned();

        // Act
        var reset = profile.ResetIfPairChanged(NewNameFingerprint);

        // Assert
        reset.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.VerifiedAtUtc.ShouldBeNull();
        profile.VerifiedBy.ShouldBeNull();
        profile.Owner.ShouldBe(NameOwner.Website);
    }

    [Fact(DisplayName = "Manual verification of a failed match should verify and record history")]
    public void VerifyManually_ShouldVerifyAndRecordHistory_WhenFailed()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = VerifyManually(profile, $"  {ValidReason}  ");

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.ManuallyVerified);
        profile.Owner.ShouldBe(NameOwner.Website);
        profile.VerifiedByName.ShouldBe(ValidActorName);
        profile.VerificationReason.ShouldBe(ValidReason);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.ManuallyVerified);
    }

    [Fact(DisplayName = "Manual verification should be refused unless the match failed for this pair")]
    public void VerifyManually_ShouldRefuse_WhenNotFailedOrPairDiffers()
    {
        // Arrange
        var pending = CreatePending();
        var failed = CreateFailed();

        // Act
        var notFailed = VerifyManually(pending);
        var otherPair = VerifyManually(failed, fingerprint: NewNameFingerprint);

        // Assert
        notFailed.FirstError.ShouldBe(TinProfileErrors.NotFailed);
        otherPair.FirstError.ShouldBe(TinProfileErrors.NotFailed);
    }

    [Theory(DisplayName = "Manual verification with a bad reason should change nothing")]
    [InlineData(1, ' ', TestDisplayName = "Blank")]
    [InlineData(501, 'x', TestDisplayName = "Too long")]
    public void VerifyManually_ShouldRefuseBadReason(int length, char character)
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = VerifyManually(profile, new string(character, length));

        // Assert
        result.IsError.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Failed);
        profile.History.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A legal name change with the same hash should keep the verification")]
    public void ChangeLegalName_ShouldKeepVerificationAndTries_WhenHashIsSame()
    {
        // Arrange
        var profile = CreateWebsiteOwned();

        // Act
        var result = ChangeName(profile, ValidFingerprint);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Verified);
        profile.AttemptsUsed.ShouldBe((short)0);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.LegalNameChanged);
    }

    [Fact(DisplayName = "A legal name change with a new hash should set Unverified")]
    public void ChangeLegalName_ShouldSetUnverified_WhenHashDiffers()
    {
        // Arrange
        var profile = CreateWebsiteOwned();

        // Act
        var result = ChangeName(profile, NewNameFingerprint);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.Owner.ShouldBe(NameOwner.Website);
        profile.TriesLeft(ValidAt).ShouldBe(3);
    }

    [Fact(DisplayName = "A name change should be refused while a check is pending")]
    public void ChangeName_ShouldRefuse_WhenPending()
    {
        // Arrange
        var pending = CreatePending();

        // Act
        var result = ChangeName(pending, NewNameFingerprint);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.CheckPending);
        pending.History.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A new legal name on a Software-owned bowler should hold the name but not the SSN")]
    public void ChangeName_ShouldHoldNameOnly_WhenSoftwareOwned()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = ChangeName(profile, NewNameFingerprint);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Owner.ShouldBe(NameOwner.WebsiteName);
        profile.HoldsName.ShouldBeTrue();
        profile.Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "A nickname change should leave the owner and status alone")]
    public void ChangeName_ShouldOnlyRecord_WhenOnlyNicknameChanges()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = ChangeName(profile, NewNameFingerprint, legalNameChanged: false);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Owner.ShouldBe(NameOwner.Software);
        profile.Status.ShouldBe(TinStatus.Failed);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.NicknameChanged);
    }

    [Fact(DisplayName = "A bowler with only the name held should be returnable")]
    public void ReturnToSoftware_ShouldGiveBack_WhenOnlyNameHeld()
    {
        // Arrange
        var profile = BowlerTaxProfile.Create(BowlerId.New());
        ChangeName(profile, ValidFingerprint);

        // Act
        var result = ReturnToSoftware(profile);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Owner.ShouldBe(NameOwner.Software);
    }

    [Fact(DisplayName = "A return should clear the verification and differences but keep the hash and tries")]
    public void ReturnToSoftware_ShouldClearVerificationAndDifferences_ButKeepHashAndTries()
    {
        // Arrange
        var profile = CreateFailed();
        VerifyManually(profile);
        profile.RecordDifference(OwnedField.LastName, ValidAt);

        // Act
        var result = ReturnToSoftware(profile);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Owner.ShouldBe(NameOwner.Software);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.VerifiedAtUtc.ShouldBeNull();
        profile.Differences.ShouldBeEmpty();
        profile.PairHash.ShouldBe(ValidPairHash);
        profile.AttemptsUsed.ShouldBe((short)1);
        profile.History.Select(entry => entry.Action)
            .ShouldBe([TaxProfileAction.ManuallyVerified, TaxProfileAction.ReturnedToSoftware]);
    }

    [Fact(DisplayName = "A failed bowler the software owns should be returnable")]
    public void ReturnToSoftware_ShouldAllowFailedSoftwareOwned()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = ReturnToSoftware(profile);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "A return should be refused while pending or with nothing to return")]
    public void ReturnToSoftware_ShouldRefuse_WhenPendingOrNotReturnable()
    {
        // Arrange
        var pending = CreatePending();
        var untouched = BowlerTaxProfileFactory.Create();

        // Act
        var whilePending = ReturnToSoftware(pending);
        var nothing = ReturnToSoftware(untouched);

        // Assert
        whilePending.FirstError.ShouldBe(TinProfileErrors.CheckPending);
        nothing.FirstError.ShouldBe(TinProfileErrors.NotReturnable);
    }

    [Fact(DisplayName = "A bowler with no Software record should not be returnable")]
    public void ReturnToSoftware_ShouldRefuse_WhenNoSoftwareRecord()
    {
        // Arrange
        var profile = CreateFailed();

        // Act
        var result = ReturnToSoftware(profile, softwareRecordId: null);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.NoSoftwareRecord);
        profile.Status.ShouldBe(TinStatus.Failed);
    }

    [Fact(DisplayName = "A repeated difference should change nothing and keep the first-seen time")]
    public void RecordDifference_ShouldReturnFalseAndKeepFirstSeen_WhenRepeated()
    {
        // Arrange
        var profile = CreateWebsiteOwned();
        profile.RecordDifference(OwnedField.LastName, ValidAt);

        // Act
        var changed = profile.RecordDifference(OwnedField.LastName, ValidAt.AddDays(7));

        // Assert
        changed.ShouldBeFalse();
        profile.Differences.ShouldHaveSingleItem().FirstSeenAtUtc.ShouldBe(ValidAt);
    }

    [Fact(DisplayName = "Clearing a difference should say whether it removed one")]
    public void ClearDifference_ShouldReturnWhetherItRemoved()
    {
        // Arrange
        var profile = CreateWebsiteOwned();
        profile.RecordDifference(OwnedField.LastName, ValidAt);

        // Act
        var first = profile.ClearDifference(OwnedField.LastName);
        var second = profile.ClearDifference(OwnedField.LastName);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        profile.Differences.ShouldBeEmpty();
    }
}