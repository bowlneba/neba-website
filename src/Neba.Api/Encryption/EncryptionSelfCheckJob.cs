using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

using Neba.Api.BackgroundJobs;

namespace Neba.Api.Encryption;

/// <summary>
/// Proves each key works: encrypt, decrypt and hash a made-up value. Staff start it from the dashboard; it never
/// fires on its own and works in staging, which has no Software database.
/// </summary>
internal sealed record EncryptionSelfCheckJob
    : IBackgroundJob
{
    public const string RecurringJobId = "encryption-self-check";

    public string JobName
        => "Encryption Self-Check Job";
}

internal sealed class EncryptionSelfCheckJobHandler(
    IEncryptor<BowlerPii> bowlerPiiEncryptor,
    IHasher<BowlerPii> bowlerPiiHasher,
    IEncryptor<AuthenticatorSecrets> authenticatorSecretsEncryptor,
    IHasher<AuthenticatorSecrets> authenticatorSecretsHasher,
    ILogger<EncryptionSelfCheckJobHandler> logger)
    : IBackgroundJobHandler<EncryptionSelfCheckJob>
{
    public async Task ExecuteAsync(EncryptionSelfCheckJob job, CancellationToken cancellationToken)
    {
        var failed = new List<string>();

        // Every key is checked before the job fails, so one run reports them all.
        if (!await CheckAsync(bowlerPiiEncryptor, bowlerPiiHasher, cancellationToken))
        {
            failed.Add(BowlerPii.Name);
        }

        if (!await CheckAsync(authenticatorSecretsEncryptor, authenticatorSecretsHasher, cancellationToken))
        {
            failed.Add(AuthenticatorSecrets.Name);
        }

        if (failed.Count > 0)
        {
            // Thrown so DiscordJobFailureFilter alerts.
            throw new InvalidOperationException($"Encryption self-check failed for: {string.Join(", ", failed)}.");
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Any failure of one key (Key Vault access, a bad setting) must be reported by name and must not stop the check of the others.")]
    private async Task<bool> CheckAsync<TKey>(IEncryptor<TKey> encryptor, IHasher<TKey> hasher, CancellationToken ct)
        where TKey : IEncryptionKey
    {
        // Made up and not SSN-shaped, so nothing about it is worth hiding.
        var value = "self-check-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

        try
        {
            var decrypted = await encryptor.DecryptAsync(await encryptor.EncryptAsync(value, ct), ct);
            var first = hasher.Hash(value);
            var second = hasher.Hash(value);

            if (!string.Equals(decrypted, value, StringComparison.Ordinal) || first != second || string.IsNullOrEmpty(first.Value))
            {
                logger.LogEncryptionSelfCheckMismatch(TKey.Name);
                return false;
            }

            logger.LogEncryptionSelfCheckPassed(TKey.Name);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The full exception is fine here: the value is made up, and the error is what shows an RBAC problem.
            logger.LogEncryptionSelfCheckFailed(exception, TKey.Name);
            return false;
        }
    }
}

internal static partial class EncryptionSelfCheckJobHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Encryption self-check passed for key {KeyName}.")]
    public static partial void LogEncryptionSelfCheckPassed(this ILogger<EncryptionSelfCheckJobHandler> logger, string keyName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Encryption self-check failed for key {KeyName}: the value did not round-trip or the hash was not stable.")]
    public static partial void LogEncryptionSelfCheckMismatch(this ILogger<EncryptionSelfCheckJobHandler> logger, string keyName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Encryption self-check failed for key {KeyName}.")]
    public static partial void LogEncryptionSelfCheckFailed(this ILogger<EncryptionSelfCheckJobHandler> logger, Exception exception, string keyName);
}
