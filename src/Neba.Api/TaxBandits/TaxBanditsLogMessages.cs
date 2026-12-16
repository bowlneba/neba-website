namespace Neba.Api.TaxBandits;

internal static partial class TaxBanditsLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "TaxBandits refused the token request with status {StatusCode}.")]
    public static partial void LogTaxBanditsTokenRefused(this ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "TaxBandits {Operation} call failed ({ExceptionType}).")]
    public static partial void LogTaxBanditsCallFailed(this ILogger logger, string operation, string exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "TaxBandits {Operation} returned status {StatusCode}, error {VendorErrorId}.")]
    public static partial void LogTaxBanditsError(this ILogger logger, string operation, int statusCode, string? vendorErrorId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Tax return {TaxReturnId} not created: the SSN on file changed.")]
    public static partial void LogTaxBanditsSsnChanged(this ILogger logger, string taxReturnId);
}