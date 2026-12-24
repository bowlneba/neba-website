namespace Neba.Api.Contracts.Fines.GiveFine;

/// <summary>The fine that was given.</summary>
public sealed record GivenFineResponse
{
    /// <summary>The new fine's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string Id { get; init; }
}
