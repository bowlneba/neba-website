using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A bowler's name exactly as sent on a return.</summary>
internal sealed record RecipientName
{
    public const int MaxPartLength = 20;

    private RecipientName()
    {
    }

    public string FirstName { get; private init; } = null!;

    public string LastName { get; private init; } = null!;

    public string? Suffix { get; private init; }

    public static ErrorOr<RecipientName> Create(string firstName, string lastName, NameSuffix? suffix)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            return TaxReturnErrors.NameRequired;
        }

        var isTooLong = firstName.Length > MaxPartLength || lastName.Length > MaxPartLength;

        return isTooLong
            ? TaxReturnErrors.NameTooLong
            : new RecipientName { FirstName = firstName, LastName = lastName, Suffix = suffix?.Value };
    }

    public override string ToString() => "[REDACTED]";
}