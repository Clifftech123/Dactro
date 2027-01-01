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

    internal static async Task ExecuteAsync(Func<Task> send)
    {
        try
        {
            await send().ConfigureAwait(false);
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }

    // S3 answers a read of something that was never set, such as a bucket policy or CORS rules, with an error. Those
    // error codes mean "not set", so they become null; every other error is thrown.
    internal static async Task<T?> ExecuteOrDefaultAsync<T>(Func<Task<T>> send, params string[] notSetErrorCodes)
        where T : class
    {
        try
        {
            return await send().ConfigureAwait(false);
        }
        catch (AmazonServiceException error) when (notSetErrorCodes.Contains(error.ErrorCode))
        {
            return null;
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }
}
