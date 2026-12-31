using Amazon;
using Amazon.Runtime;

namespace Dactro.Internal;

/// <summary>
/// Copies <see cref="DactroOptions"/> to the settings of an AWS SDK client.
/// </summary>
internal static class DactroOptionsExtensions
{
    internal static void ApplyTo(this DactroOptions options, ClientConfig config)
    {
        if (options.Region is { } region)
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
        }

        // Set after the Region: a service URL replaces the endpoint, and requests are still signed for the Region.
        if (options.ServiceUrl is { } url)
        {
            config.ServiceURL = url.AbsoluteUri;
            if (options.Region is { } signingRegion)
                config.AuthenticationRegion = signingRegion;
        }

        if (options.Retry.MaxErrorRetry is { } retries)
            config.MaxErrorRetry = retries;
        if (options.Retry.Mode is { } mode)
            config.RetryMode = mode;
    }
}
