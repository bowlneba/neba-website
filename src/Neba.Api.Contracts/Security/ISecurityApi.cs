using Neba.Api.Contracts.Security.ChangePassword;
using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;
using Neba.Api.Contracts.Security.CreateUser;
using Neba.Api.Contracts.Security.ForgotPassword;
using Neba.Api.Contracts.Security.GetCurrentUser;
using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Contracts.Security.GetUser;
using Neba.Api.Contracts.Security.GetUserCounts;
using Neba.Api.Contracts.Security.ListRoles;
using Neba.Api.Contracts.Security.ListUsers;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Contracts.Security.RefreshToken;
using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;
using Neba.Api.Contracts.Security.ResetPassword;
using Neba.Api.Contracts.Security.SetPasswordFromToken;
using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.Contracts.Security.StartTwoFactorSetup;
using Neba.Api.Contracts.Security.TurnOffTwoFactor;
using Neba.Api.Contracts.Security.UpdateUser;
using Neba.Api.Contracts.Security.VerifyTwoFactorCode;

using Refit;

namespace Neba.Api.Contracts.Security;

/// <summary>Defines the Security API contract for authentication and account management.</summary>
public interface ISecurityApi
{
    /// <summary>Checks email and password, returning tokens, or a challenge for a user with two-factor sign-in.</summary>
    [Post("/security/login")]
    Task<IApiResponse<LoginResponse>> LoginAsync([Body] LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>The second step of a two-factor sign-in. Anonymous.</summary>
    [Post("/security/login/two-factor")]
    Task<IApiResponse<SignInWithTwoFactorResponse>> SignInWithTwoFactorAsync([Body] SignInWithTwoFactorRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns the current user's two-factor sign-in status.</summary>
    [Get("/security/me/two-factor")]
    Task<IApiResponse<GetTwoFactorStatusResponse>> GetTwoFactorStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a pending authenticator key for the current user.</summary>
    [Post("/security/me/two-factor/authenticator-key")]
    Task<IApiResponse<StartTwoFactorSetupResponse>> StartTwoFactorSetupAsync([Body] StartTwoFactorSetupRequest request, CancellationToken cancellationToken = default);

    /// <summary>Turns two-factor sign-in on and returns recovery codes and a new token pair.</summary>
    [Put("/security/me/two-factor")]
    Task<IApiResponse<ConfirmTwoFactorSetupResponse>> ConfirmTwoFactorSetupAsync([Body] ConfirmTwoFactorSetupRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes a two-factor code and returns a new token pair that counts as a recent code.</summary>
    [Post("/security/me/two-factor/verifications")]
    Task<IApiResponse<VerifyTwoFactorCodeResponse>> VerifyTwoFactorCodeAsync([Body] VerifyTwoFactorCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Replaces the current user's recovery codes and returns a new token pair.</summary>
    [Post("/security/me/two-factor/recovery-codes")]
    Task<IApiResponse<ReplaceRecoveryCodesResponse>> ReplaceRecoveryCodesAsync([Body] ReplaceRecoveryCodesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Turns two-factor sign-in off. Returns a new token pair, or 204 with no body when already off.</summary>
    [Delete("/security/me/two-factor")]
    Task<IApiResponse<TurnOffTwoFactorResponse>> TurnOffTwoFactorAsync([Body] TurnOffTwoFactorRequest request, CancellationToken cancellationToken = default);

    /// <summary>Resets another user's two-factor sign-in. Requires System.EditUser.</summary>
    [Delete("/security/users/{userId}/two-factor")]
    Task<IApiResponse> ResetTwoFactorAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Exchanges a valid refresh token for a new token pair.</summary>
    [Post("/security/refresh")]
    Task<IApiResponse<RefreshTokenResponse>> RefreshTokenAsync([Body] RefreshTokenRequest request, CancellationToken cancellationToken = default);

    /// <summary>Revokes the current user's refresh token.</summary>
    [Post("/security/logout")]
    Task<IApiResponse> LogoutAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the current authenticated user's profile.</summary>
    [Get("/security/me")]
    Task<IApiResponse<GetCurrentUserResponse>> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    /// <summary>Resets any user's password directly (Admin only). No current password or email token required.</summary>
    [Post("/security/password/reset")]
    Task<IApiResponse> ResetPasswordAsync([Body] ResetPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sets a new password using a token (invite/reset), and confirms the user's email. Anonymous.</summary>
    [Post("/security/password/set-from-token")]
    Task<IApiResponse> SetPasswordFromTokenAsync([Body] SetPasswordFromTokenRequest request, CancellationToken cancellationToken = default);

    /// <summary>Emails a password reset link if an account exists for the address. Always succeeds. Anonymous.</summary>
    [Post("/security/password/forgot")]
    Task<IApiResponse> ForgotPasswordAsync([Body] ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the current user's password and returns a fresh token pair.</summary>
    [Post("/security/password/change")]
    Task<IApiResponse<ChangePasswordResponse>> ChangePasswordAsync([Body] ChangePasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Creates a new user account. No password set — an invitation email is sent.</summary>
    [Post("/security/users")]
    Task<IApiResponse<CreateUserResponse>> CreateUserAsync([Body] CreateUserRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lists user accounts, including email confirmation status and assigned roles.</summary>
    [Get("/security/users")]
    Task<IApiResponse<PaginationResponse<UserSummaryResponse>>> ListUsersAsync(
        string? search = null,
        bool? emailConfirmed = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>Counts the accounts that are waiting on something. Requires System.GetUsers.</summary>
    [Get("/security/users/counts")]
    Task<IApiResponse<UserCountsResponse>> GetUserCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns one user with roles and permission overrides.</summary>
    [Get("/security/users/{userId}")]
    Task<IApiResponse<UserDetailResponse>> GetUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Lists every role with the permissions it grants.</summary>
    [Get("/security/roles")]
    Task<IApiResponse<ListRolesResponse>> ListRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces a user's permission overrides.</summary>
    [Put("/security/users/{userId}")]
    Task<IApiResponse> UpdateUserAsync(string userId, [Body] UpdateUserRequest request, CancellationToken cancellationToken = default);
}