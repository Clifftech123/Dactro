namespace Dactro.S3;

/// <summary>
/// The <see cref="IS3StorageClient"/> that works with Amazon S3 through the AWS SDK.
/// </summary>
public sealed partial class S3StorageClient : IS3StorageClient
{
    private readonly IAmazonS3 _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="S3StorageClient"/> class.
    /// </summary>
    /// <param name="client">
    /// The <see cref="IAmazonS3"/> client that sends the requests.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> is <c>null</c>.
    /// </exception>
    public S3StorageClient(IAmazonS3 client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }
}
