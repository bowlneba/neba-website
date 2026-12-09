using Neba.Api.Encryption;

namespace Neba.TestFactory.Encryption;

/// <summary>Counts wraps and unwraps, each of which is a Key Vault call in production.</summary>
internal sealed class CountingKeyWrapper(IKeyWrapper inner) : IKeyWrapper
{
    private int _wraps;
    private int _unwraps;

    public int Wraps => Volatile.Read(ref _wraps);

    public int Unwraps => Volatile.Read(ref _unwraps);

    public Task<WrappedKey> WrapAsync(byte[] key, CancellationToken ct)
    {
        Interlocked.Increment(ref _wraps);

        return inner.WrapAsync(key, ct);
    }

    public Task<byte[]> UnwrapAsync(string keyVersion, byte[] wrappedKey, CancellationToken ct)
    {
        Interlocked.Increment(ref _unwraps);

        return inner.UnwrapAsync(keyVersion, wrappedKey, ct);
    }
}
