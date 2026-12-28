namespace Neba.Api.Contracts.Series.SetFinaleOrder;

/// <summary>Set Finale order request.</summary>
public sealed record SetFinaleOrderRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string Id { get; init; }

    /// <summary>The finishing order.</summary>
    public required SetFinaleOrderInput FinishingOrder { get; init; }
}