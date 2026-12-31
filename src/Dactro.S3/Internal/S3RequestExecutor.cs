using Amazon.Runtime;

namespace Dactro.S3.Internal;

/// <summary>
/// Sends one S3 request and turns an AWS error into an <see cref="AwsServiceException"/>.
/// </summary>
internal static class S3RequestExecutor
{
    internal static async Task<T> ExecuteAsync<T>(Func<Task<T>> send)
    {
        try
        {
            return await send().ConfigureAwait(false);
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }
}
