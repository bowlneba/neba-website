using Ardalis.SmartEnum;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>Whether a <see cref="BowlerFine"/> is still owed.</summary>
public sealed class FineStatus : SmartEnum<FineStatus>
{
    /// <summary>The bowler owes it.</summary>
    public static readonly FineStatus Unpaid = new(nameof(Unpaid), 0);

    /// <summary>Paid in full, in cash.</summary>
    public static readonly FineStatus Paid = new(nameof(Paid), 1);

    /// <summary>The bowler was let off, with a reason.</summary>
    public static readonly FineStatus Waived = new(nameof(Waived), 2);

    private FineStatus(string name, int value) : base(name, value) { }
}
