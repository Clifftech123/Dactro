using Amazon;
using Microsoft.Extensions.Options;

namespace Dactro.Internal;

/// <summary>
/// Checks <see cref="DactroOptions"/> when the application starts.
/// </summary>
internal sealed class DactroOptionsValidator : IValidateOptions<DactroOptions>
{
    public ValidateOptionsResult Validate(string? name, DactroOptions options)
    {
        if (options.Region is { } region && !IsKnownRegion(region))
            return ValidateOptionsResult.Fail($"Dactro:Region '{region}' is not an AWS Region, such as eu-west-1.");

        if (options.ServiceUrl is { } url && !IsSafeServiceUrl(url))
            return ValidateOptionsResult.Fail(
                "Dactro:ServiceUrl must use HTTPS, or HTTP on this machine, without a user name, query or fragment.");

        if (options.Retry.MaxErrorRetry is < 0 or > DactroRetryOptions.MaxErrorRetryLimit)
            return ValidateOptionsResult.Fail(
                $"Dactro:Retry:MaxErrorRetry must be from 0 to {DactroRetryOptions.MaxErrorRetryLimit}.");

        return ValidateOptionsResult.Success;
    }

    private static bool IsKnownRegion(string region) =>
        RegionEndpoint.EnumerableAllRegions.Any(known => known.SystemName == region);

    // Requests carry signed credentials, so plain HTTP is only accepted when it never leaves the machine.
    private static bool IsSafeServiceUrl(Uri url) =>
        url.IsAbsoluteUri
        && (url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback))
        && url.UserInfo.Length == 0
        && url.Query.Length == 0
        && url.Fragment.Length == 0;
}
