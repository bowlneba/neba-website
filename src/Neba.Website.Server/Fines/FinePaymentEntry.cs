namespace Neba.Website.Server.Fines;

/// <summary>What staff entered in <see cref="MarkFinePaidModal"/>.</summary>
/// <param name="PaidOn">The date paid.</param>
/// <param name="SquadId">The squad; null for the finals, and for a payment between tournaments.</param>
public sealed record FinePaymentEntry(DateOnly PaidOn, string? SquadId);
