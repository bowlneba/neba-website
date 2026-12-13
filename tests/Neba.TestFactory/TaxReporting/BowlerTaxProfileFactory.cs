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
    public static readonly Guid ValidRequestId = new("7b0d3f6e-1c52-4c1d-9a55-3a1c7f0e2b11");
    public static readonly DateTimeOffset ValidAt = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    public static BowlerTaxProfile Create(BowlerId? bowlerId = null)
        => BowlerTaxProfile.Create(bowlerId ?? BowlerId.New());

    public static BowlerTaxProfile CreatePending(
        BowlerId? bowlerId = null,
        string? pairHash = null,
        Guid? requestId = null,
        DateTimeOffset? at = null,
        bool submitted = true)
    {
        var profile = Create(bowlerId);
        var request = requestId ?? ValidRequestId;
        profile.BeginCheck(pairHash ?? ValidPairHash, request, at ?? ValidAt);

        if (submitted)
        {
            profile.RecordSubmission(request, ValidSubmissionId, ValidRecordId);
        }

        return profile;
    }

    // Verified, so the website owns the name.
    public static BowlerTaxProfile CreateWebsiteOwned(BowlerId? bowlerId = null, string? pairHash = null)
    {
        var profile = CreatePending(bowlerId, pairHash);
        profile.ApplyResult(ValidRequestId, pairHash ?? ValidPairHash, TinAnswer.Matched, ValidAt);

        return profile;
    }

    public static BowlerTaxProfile CreateFailed(BowlerId? bowlerId = null, string? pairHash = null)
    {
        var profile = CreatePending(bowlerId, pairHash);
        profile.ApplyResult(ValidRequestId, pairHash ?? ValidPairHash, TinAnswer.NotMatched, ValidAt);

        return profile;
    }

    public static BowlerTaxProfile CreateManuallyVerified(BowlerId? bowlerId = null, string? pairHash = null)
    {
        var profile = CreateFailed(bowlerId, pairHash);
        profile.VerifyManually(pairHash ?? ValidPairHash, ValidReason, ValidActorId, ValidActorName, ValidAt);

        return profile;
    }

    public static IReadOnlyCollection<BowlerTaxProfile> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<BowlerTaxProfile> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(new BowlerId(Ulid.BogusString(faker))))];
}
