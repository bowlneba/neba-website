using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>What staff entered in <see cref="FineFormModal"/>.</summary>
public sealed record FineFormEntry(string BowlerId, string BowlerName, BowlerFineInput Fine);
