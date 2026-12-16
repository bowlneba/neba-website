namespace Neba.Api.Features.TaxReporting;

/// <summary>Who is calling, from the token.</summary>
internal sealed record FilingCaller(Ulid? UserId, string Name)
{
    public override string ToString() => UserId?.ToString() ?? "unknown";
}
