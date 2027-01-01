using Dactro.S3;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dactro;

/// <summary>
/// Adds Amazon S3 to a <see cref="DactroBuilder"/>.
/// </summary>
public static class S3BuilderExtensions
{
    /// <summary>
    /// The <see cref="AddS3"/> operation registers <see cref="IS3StorageClient"/>, <see cref="IS3BucketClient"/> and
    /// the Amazon S3 client <see cref="IAmazonS3"/> as singletons. Clients the application registered before are kept.
    /// </summary>
    /// <remarks>
    /// The Amazon S3 client uses the Region, service URL and retry settings of <see cref="DactroOptions"/>.
    /// Credentials are found the way the AWS SDK finds them. When a service URL is set, such as a local emulator,
    /// requests use path-style addresses, because a local endpoint has no subdomain for each bucket.
    /// <see cref="IAmazonS3"/> stays available for everything the two clients do not cover.
    /// </remarks>
    /// <param name="builder">
    /// The <see cref="DactroBuilder"/> to add the clients to.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>, so more services can be added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddS3(this DactroBuilder builder)
    {
        builder.AddAwsClient<IAmazonS3, AmazonS3Config>(config =>
        {
            if (config.ServiceURL is not null)
                config.ForcePathStyle = true;
            return new AmazonS3Client(config);
        });
        builder.Services.TryAddSingleton<IS3StorageClient, S3StorageClient>();
        builder.Services.TryAddSingleton<IS3BucketClient, S3BucketClient>();
        return builder;
    }
}
