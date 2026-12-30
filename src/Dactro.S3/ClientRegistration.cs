using Amazon.S3;

namespace Dactro;

/// <summary>Registers the Amazon S3 client.</summary>
public static class S3ClientRegistration
{
    /// <summary>
    /// Registers the Amazon S3 client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddS3(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonS3>(_ => new AmazonS3Client());
}
