namespace Dactro.S3;

/// <summary>
/// A downloaded object. Dispose it to close the connection to AWS.
/// </summary>
public sealed class S3Download : IDisposable, IAsyncDisposable
{
    private readonly IDisposable _response;

    internal S3Download(GetObjectResponse response)
    {
        _response = response;
        Content = response.ResponseStream;
        ContentType = response.Headers.ContentType;
        ContentLength = response.ContentLength;
        ContentRange = response.ContentRange;
        CacheControl = response.Headers.CacheControl;
        ContentDisposition = response.Headers.ContentDisposition;
        ContentEncoding = response.Headers.ContentEncoding;
        LastModified = response.LastModified.ToUtcDateTimeOffset();
        ETag = response.ETag;
        VersionId = response.VersionId;
        StorageClass = response.StorageClass;
        Metadata = response.Metadata.ToReadOnlyDictionary();
    }

    internal S3Download(TransferUtilityOpenStreamResponse response)
    {
        _response = response;
        Content = response.ResponseStream;
        ContentType = response.Headers.ContentType;
        ContentLength = response.Headers.ContentLength;
        ContentRange = response.ContentRange;
        CacheControl = response.Headers.CacheControl;
        ContentDisposition = response.Headers.ContentDisposition;
        ContentEncoding = response.Headers.ContentEncoding;
        LastModified = response.LastModified.ToUtcDateTimeOffset();
        ETag = response.ETag;
        VersionId = response.VersionId;
        StorageClass = response.StorageClass;
        Metadata = response.Metadata.ToReadOnlyDictionary();
    }

    /// <summary>
    /// Gets the content of the object. Read it before the download is disposed.
    /// </summary>
    public Stream Content { get; }

    /// <summary>
    /// Gets the media type of the content, such as <c>application/pdf</c>.
    /// </summary>
    public string? ContentType { get; }

    /// <summary>
    /// Gets the number of bytes in <see cref="Content"/>.
    /// </summary>
    public long ContentLength { get; }

    /// <summary>
    /// Gets the range that was returned, such as <c>bytes 0-99/2048</c>, when a range was asked for.
    /// </summary>
    public string? ContentRange { get; }

    /// <summary>
    /// Gets the <c>Cache-Control</c> header stored with the object.
    /// </summary>
    public string? CacheControl { get; }

    /// <summary>
    /// Gets the <c>Content-Disposition</c> header stored with the object.
    /// </summary>
    public string? ContentDisposition { get; }

    /// <summary>
    /// Gets the <c>Content-Encoding</c> header stored with the object.
    /// </summary>
    public string? ContentEncoding { get; }

    /// <summary>
    /// Gets when the object was last written, or <c>null</c> when AWS did not return it.
    /// </summary>
    public DateTimeOffset? LastModified { get; }

    /// <summary>
    /// Gets the entity tag of the object, which changes when its content changes.
    /// </summary>
    public string? ETag { get; }

    /// <summary>
    /// Gets the version ID of the object, or <c>null</c> when the bucket has no versioning.
    /// </summary>
    public string? VersionId { get; }

    /// <summary>
    /// Gets the <see cref="S3StorageClass"/> of the object. AWS leaves it out for <c>STANDARD</c>.
    /// </summary>
    public S3StorageClass? StorageClass { get; }

    /// <summary>
    /// Gets the user-defined metadata stored with the object, without the <c>x-amz-meta-</c> prefix.
    /// </summary>
    public IReadOnlyDictionary<string, string> Metadata { get; }

    /// <summary>
    /// Closes the content and the connection to AWS.
    /// </summary>
    public void Dispose() => _response.Dispose();

    /// <summary>
    /// Closes the content and the connection to AWS.
    /// </summary>
    /// <returns>
    /// A <see cref="ValueTask"/> that completes when the download is closed.
    /// </returns>
    public ValueTask DisposeAsync()
    {
        _response.Dispose();
        return ValueTask.CompletedTask;
    }
}
