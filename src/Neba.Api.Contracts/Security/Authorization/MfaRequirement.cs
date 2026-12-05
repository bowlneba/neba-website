using Microsoft.AspNetCore.Authorization;

namespace Neba.Api.Contracts.Security.Authorization;

/// <summary>An authorization requirement satisfied when the current session signed in with two factors.</summary>
public sealed class MfaRequirement
    : IAuthorizationRequirement;