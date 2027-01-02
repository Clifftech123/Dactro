using Amazon.Runtime;

namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Sends one DynamoDB request and turns an AWS error into an <see cref="AwsServiceException"/>.
/// </summary>
internal static class DynamoDBRequestExecutor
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

    // DynamoDB answers a read of something that was never set, such as a resource policy, with an error. Those error
    // codes mean "not there", so they become null; every other error is thrown.
    internal static async Task<T?> ExecuteOrDefaultAsync<T>(Func<Task<T>> send, params string[] notFoundErrorCodes)
        where T : class
    {
        try
        {
            return await send().ConfigureAwait(false);
        }
        catch (AmazonServiceException error) when (notFoundErrorCodes.Contains(error.ErrorCode))
        {
            return null;
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }
}
