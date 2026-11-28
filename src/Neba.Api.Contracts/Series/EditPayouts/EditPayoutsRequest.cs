namespace Neba.Api.Contracts.Series.EditPayouts;

/// <summary>Edit payouts request.</summary>
public sealed record EditPayoutsRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The amounts to correct.</summary>
    public required EditPayoutsInput Payouts { get; init; }
}
