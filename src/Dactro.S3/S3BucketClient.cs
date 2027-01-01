namespace Dactro.S3;

/// <summary>
/// The <see cref="IS3BucketClient"/> that works with Amazon S3 buckets through the AWS SDK.
/// </summary>
public sealed partial class S3BucketClient : IS3BucketClient
{
    private readonly IAmazonS3 _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="S3BucketClient"/> class.
    /// </summary>
    /// <param name="client">
    /// The <see cref="IAmazonS3"/> client that sends the requests.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> is <c>null</c>.
    /// </exception>
    public S3BucketClient(IAmazonS3 client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    // Most bucket operations take only the bucket name; these check it and the token before the request is sent.
    private static async Task SendAsync(string bucketName, Func<Task> send, CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(bucketName);
        cancellationToken.ThrowIfCancellationRequested();
        await S3RequestExecutor.ExecuteAsync(send).ConfigureAwait(false);
    }

    private static async Task<T> SendAsync<T>(string bucketName, Func<Task<T>> send,
        CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(bucketName);
        cancellationToken.ThrowIfCancellationRequested();
        return await S3RequestExecutor.ExecuteAsync(send).ConfigureAwait(false);
    }

    private static async Task<T?> GetOrDefaultAsync<T>(string bucketName, Func<Task<T>> send,
        CancellationToken cancellationToken, params string[] notSetErrorCodes)
        where T : class
    {
        S3ArgumentGuard.BucketName(bucketName);
        cancellationToken.ThrowIfCancellationRequested();
        return await S3RequestExecutor.ExecuteOrDefaultAsync(send, notSetErrorCodes).ConfigureAwait(false);
    }

    // S3 Analytics, Inventory, Metrics and Intelligent-Tiering each keep up to 1,000 named configurations per bucket.
    // A read of an ID that does not exist returns nothing from the SDK, or the error NoSuchConfiguration.
    private const string NoSuchConfiguration = "NoSuchConfiguration";

    // Deleting a configuration that is not there does nothing, as for every delete in this client.
    private static async Task DeleteConfigurationAsync(string bucketName, Func<Task> send,
        CancellationToken cancellationToken)
    {
        try
        {
            await SendAsync(bucketName, send, cancellationToken).ConfigureAwait(false);
        }
        catch (AwsServiceException error) when (error.ErrorCode == NoSuchConfiguration)
        {
        }
    }
}
