using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dactro.S3;

public static class S3Registration
{
    public static DactroBuilder AddS3<T>(this DactroBuilder builder, string section) where T : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Bind<T>(section);
        builder.Services.TryAddSingleton<IAmazonS3>(_ => new AmazonS3Client());
        builder.Services.TryAddSingleton<IS3Storage<T>, S3Storage<T>>();
        return builder;
    }
}

public interface IS3Storage<T> where T : class
{
    BucketOperations Bucket(Func<T, string> selector);
}

internal sealed class S3Storage<T>(IAmazonS3 client, IOptions<T> options) : IS3Storage<T> where T : class
{
    public BucketOperations Bucket(Func<T, string> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var name = selector(options.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new BucketOperations(client, name);
    }
}

public sealed class BucketOperations
{
    private readonly IAmazonS3 _client;
    private readonly string _name;

    internal BucketOperations(IAmazonS3 client, string name)
    {
        _client = client;
        _name = name;
    }

    /// <summary>Uploads from the current position. The caller owns the stream. Existing keys may be replaced.</summary>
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
