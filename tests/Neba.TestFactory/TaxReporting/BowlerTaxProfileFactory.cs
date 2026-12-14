using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class BowlerTaxProfileFactory
{
    public const string ValidSubmissionId = "submission-1";
    public const string ValidRecordId = "record-1";
    public const string ValidReason = "Checked against the card";
    public const string ValidActorId = "staff-1";
    public const string ValidActorName = "staff@example.com";

    public static readonly string ValidPairHash = new string('A', 43) + "=";
    public static readonly string OtherPairHash = new string('B', 43) + "=";
    public static readonly string ValidSsnHash = new string('C', 43) + "=";
    public static readonly string OtherSsnHash = new string('D', 43) + "=";

    public static readonly TinFingerprint ValidFingerprint = new(ValidPairHash, ValidSsnHash);
    public static readonly TinFingerprint NewNameFingerprint = new(OtherPairHash, ValidSsnHash);
    public static readonly TinFingerprint NewSsnFingerprint = new(OtherPairHash, OtherSsnHash);
    public static readonly Guid ValidRequestId = new("7b0d3f6e-1c52-4c1d-9a55-3a1c7f0e2b11");
    public static readonly DateTimeOffset ValidAt = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    public static BowlerTaxProfile Create(BowlerId? bowlerId = null)
        => BowlerTaxProfile.Create(bowlerId ?? BowlerId.New());

    public static BowlerTaxProfile CreatePending(
        BowlerId? bowlerId = null,
        TinFingerprint? fingerprint = null,
        Guid? requestId = null,
        DateTimeOffset? at = null,
        bool submitted = true)
    {
        var profile = Create(bowlerId);
        var request = requestId ?? ValidRequestId;
        profile.BeginCheck(fingerprint ?? ValidFingerprint, request, at ?? ValidAt);

        if (submitted)
        {
            profile.RecordSubmission(request, ValidSubmissionId, ValidRecordId);
        }

        return profile;
    }

    // Verified, so the website owns the name.
    // Pass a requestId when saving more than one: the column is unique.
    public static BowlerTaxProfile CreateWebsiteOwned(
        BowlerId? bowlerId = null, TinFingerprint? fingerprint = null, Guid? requestId = null)
    {
        var profile = CreatePending(bowlerId, fingerprint, requestId);
        profile.ApplyResult(requestId ?? ValidRequestId, fingerprint ?? ValidFingerprint, TinAnswer.Matched, ValidAt);

        return profile;
    }

    /// <summary>The website holds the legal name; the SSN still follows the Software.</summary>
    public static BowlerTaxProfile CreateNameHeld(BowlerId? bowlerId = null, TinFingerprint? fingerprint = null)
    {
        var profile = BowlerTaxProfile.Create(bowlerId ?? BowlerId.New());
        profile.ChangeName(fingerprint ?? ValidFingerprint, true, ValidReason, ValidActorId, ValidActorName, ValidAt);

        return profile;
    }

    public static BowlerTaxProfile CreateFailed(
        BowlerId? bowlerId = null, TinFingerprint? fingerprint = null, Guid? requestId = null)
    {
        var profile = CreatePending(bowlerId, fingerprint, requestId);
        profile.ApplyResult(requestId ?? ValidRequestId, fingerprint ?? ValidFingerprint, TinAnswer.NotMatched, ValidAt);

        return profile;
    }

    public static BowlerTaxProfile CreateManuallyVerified(
        BowlerId? bowlerId = null, TinFingerprint? fingerprint = null, Guid? requestId = null)
    {
        var profile = CreateFailed(bowlerId, fingerprint, requestId);
        profile.VerifyManually(fingerprint ?? ValidFingerprint, ValidReason, ValidActorId, ValidActorName, ValidAt);

        return profile;
    }

    public static IReadOnlyCollection<BowlerTaxProfile> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<BowlerTaxProfile> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(new BowlerId(Ulid.BogusString(faker))))];
}