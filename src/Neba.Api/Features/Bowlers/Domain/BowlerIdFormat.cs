namespace Neba.Api.Features.Bowlers.Domain;

internal static class BowlerIdFormat
{
    public static bool IsUlid(string? value)
        => Ulid.TryParse(value, out _);
}
