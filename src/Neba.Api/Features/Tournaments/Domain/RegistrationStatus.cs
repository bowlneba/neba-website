using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Whether a <see cref="Registration"/> has been paid.
/// </summary>
public sealed class RegistrationStatus
    : SmartEnum<RegistrationStatus>
{
    /// <summary>
    /// Holds a spot in the squad and has not paid.
    /// </summary>
    public static readonly RegistrationStatus Reserved = new(nameof(Reserved), 0);

    /// <summary>
    /// Has paid. Does not say where or how, or that the bowler arrived.
    /// </summary>
    public static readonly RegistrationStatus Paid = new(nameof(Paid), 1);

    private RegistrationStatus(string name, int value)
        : base(name, value)
    { }
}
