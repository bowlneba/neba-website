namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The person behind a filing and when their two-factor code was accepted.</summary>
internal sealed record FilingActor(string Id, string Name, DateTimeOffset? TwoFactorAcceptedAtUtc)
{
    public override string ToString() => Id;
}
