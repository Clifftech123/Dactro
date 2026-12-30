using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dactro.S3;

/// <summary>Registers typed S3 storage.</summary>
public static class S3Registration
{
    /// <summary>
    /// Registers the S3 client and <see cref="IS3Storage{T}"/>, with bucket names bound from a configuration section.
    /// </summary>
    /// <typeparam name="T">The settings class that holds the bucket names.</typeparam>
    /// <param name="builder">The Dactro builder.</param>
    /// <param name="section">The name of the configuration section.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddS3<T>(this DactroBuilder builder, string section) where T : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Bind<T>(section);
        builder.AddS3();
        builder.Services.TryAddSingleton<IS3Storage<T>, S3Storage<T>>();
        return builder;
    }
}

/// <summary>
/// Uploads objects to the buckets named in the settings class <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The settings class that holds the bucket names.</typeparam>
public interface IS3Storage<T> where T : class
{
    /// <summary>Chooses a bucket from the settings.</summary>
    /// <param name="selector">Returns the bucket name from the settings.</param>
    /// <returns>The operations of that bucket.</returns>
    /// <exception cref="ArgumentException">The bucket name is empty or white space.</exception>
    BucketOperations Bucket(Func<T, string> selector);
}

internal sealed class S3Storage<T>(IAmazonS3 client, IOptions<T> options) : IS3Storage<T> where T : class
{
    /// <inheritdoc />
    public BucketOperations Bucket(Func<T, string> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var name = selector(options.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new BucketOperations(client, name);
    }
}

/// <summary>The operations of one bucket.</summary>
public sealed class BucketOperations
{
    private readonly IAmazonS3 _client;
    private readonly string _name;

    internal BucketOperations(IAmazonS3 client, string name)
    {
        _client = client;
        _name = name;
    }

    /// <summary>
    /// The <see cref="UploadAsync"/> operation uploads a stream from its current position. An object with the same
    /// key is replaced. The caller owns the stream.
    /// </summary>
    /// <param name="key">The key of the object.</param>
    /// <param name="stream">The content. It must be readable.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The response of Amazon S3.</returns>
    /// <exception cref="ArgumentException">The key is blank, or the stream cannot be read.</exception>
    public Task<PutObjectResponse> UploadAsync(string key, Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead) throw new ArgumentException("A readable stream is required.", nameof(stream));
        cancellationToken.ThrowIfCancellationRequested();
        return _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _name,
            Key = key,
            InputStream = stream,
            AutoCloseStream = false,
            AutoResetStreamPosition = false
        }, cancellationToken);
    }
}
