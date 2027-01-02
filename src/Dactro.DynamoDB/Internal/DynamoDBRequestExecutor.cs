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
}
