namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Who can be prepared, and when a draft is out of date. Review, Prepare and File all use these.</summary>
internal static class FilingCandidateRules
{
    public static IReadOnlyList<FilingBlockReason> BlockReasons(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        List<FilingBlockReason> reasons = [];

        if (!candidate.HasSsnOnFile || candidate.SsnHash is null)
        {
            reasons.Add(FilingBlockReason.NoSsn);
        }
        else if (candidate.TinPairChanged
            || (candidate.TinStatus != TinStatus.Verified && candidate.TinStatus != TinStatus.ManuallyVerified))
        {
            reasons.Add(FilingBlockReason.TinNotVerified);
        }

        var address = RecipientAddress.Create(candidate.Address);

        if (address.IsError)
        {
            reasons.Add(address.FirstError == TaxReturnErrors.AddressTooLong
                ? FilingBlockReason.AddressTooLong
                : FilingBlockReason.NoAddress);
        }

        if (candidate.Name.Problem is { } problem)
        {
            reasons.Add(problem);
        }

        if (candidate.SharesSsn)
        {
            reasons.Add(FilingBlockReason.SharedSsn);
        }

        return reasons;
    }

    /// <summary>What a draft would be built from now. Null when the bowler is not to be filed.</summary>
    public static TaxReturnDraftInput? DraftInput(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        if (candidate.IsLeftOut || !candidate.IsAtOrOverThreshold || BlockReasons(candidate).Count > 0)
        {
            return null;
        }

        var address = RecipientAddress.Create(candidate.Address);
        var amounts = ReturnAmounts.Create(candidate.Earnings);

        return address.IsError || amounts.IsError || candidate.Name.Name is not { } name || candidate.SsnHash is not { } ssnHash
            ? null
            : new TaxReturnDraftInput(name, address.Value, candidate.Email, amounts.Value, ssnHash);
    }

    /// <summary>True when the bowler's latest return does not stop a new one. An Error row is discarded first.</summary>
    public static bool IsOpenToPrepare(TaxReturn? latest)
        => latest is null || !latest.Status.IsLive || latest.Status == TaxReturnStatus.Error;

    public static bool NeedsAddressReason(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        return candidate.Address is { Coordinates: null };
    }

    /// <summary>Whether Prepare asks staff to verify the address before mailing to it.</summary>
    public static bool AsksToVerifyFirst(FilingCandidate candidate, DeliveryMethod delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);

        return NeedsAddressReason(candidate) && !candidate.AddressCannotBeVerified && delivery.IncludesMail;
    }

    /// <summary>A draft that File must refuse.</summary>
    public static bool IsDraftStale(TaxReturn draft, FilingCandidate candidate)
        => StaleReasons(draft, candidate).Count > 0;

    /// <summary>What changed since the draft was made. Empty when the draft is current.</summary>
    public static IReadOnlyList<StaleDraftReason> StaleReasons(TaxReturn draft, FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var now = DraftInput(candidate);

        if (now is null)
        {
            return [StaleDraftReason.NoLongerEligible];
        }

        var then = draft.ReadDraftInput();
        List<StaleDraftReason> reasons = [];

        if (now.Amounts != then.Amounts)
        {
            reasons.Add(StaleDraftReason.Amount);
        }

        if (now.Name != then.Name)
        {
            reasons.Add(StaleDraftReason.BowlerName);
        }

        if (now.Email != then.Email)
        {
            reasons.Add(StaleDraftReason.Email);
        }

        if (now.Address != then.Address)
        {
            reasons.Add(StaleDraftReason.Address);
        }

        if (now.SsnHash != then.SsnHash)
        {
            reasons.Add(StaleDraftReason.Ssn);
        }

        return reasons;
    }
}
