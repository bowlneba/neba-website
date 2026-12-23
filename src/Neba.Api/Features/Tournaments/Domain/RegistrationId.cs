using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Unique identifier for a registration.
/// </summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct RegistrationId;
