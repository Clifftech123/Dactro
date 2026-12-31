namespace Dactro.S3;

/// <summary>
/// Uploads, downloads, lists and deletes objects in Amazon S3 buckets, and creates presigned URLs.
/// </summary>
/// <remarks>
/// Register it with <c>AddS3()</c>. The guide is at https://github.com/Clifftech123/Dactro/blob/main/docs/s3.md.
/// When AWS returns an error, an <see cref="AwsServiceException"/> will be thrown with the status code, error code
/// and request ID.
/// </remarks>
public interface IS3StorageClient
{
    /// <summary>
    /// The <see cref="UploadAsync"/> operation uploads a stream as an object, from the stream's current position.
    /// By default an object with the same key is replaced.
    /// </summary>
    /// <remarks>
    /// One upload sends up to 5 GB; AWS recommends multipart upload for objects of 100 MB or more. The caller owns
    /// the stream: it is not closed or rewound. Set <see cref="S3UploadOptions.Overwrite"/> to <c>false</c> to keep
    /// an existing object, or <see cref="S3UploadOptions.IfMatch"/> to replace only the version you read; AWS
    /// returns 412 Precondition Failed otherwise. Needs the <c>s3:PutObject</c> permission, and
    /// <c>s3:PutObjectTagging</c> when tags are set.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="content">
    /// The content to upload. It must be readable and support seeking, because AWS needs its length before the upload
    /// starts.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3UploadOptions"/> for content headers, metadata, tags, storage, encryption and
    /// conditions.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3UploadResult"/> with the ETag and version ID of the new object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, <paramref name="content"/> cannot be
    /// read or seeked or is longer than 5 GB, or <paramref name="options"/> has invalid tags or conflicting conditions.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="content"/> is <c>null</c>.
    /// </exception>
    Task<S3UploadResult> UploadAsync(string bucketName, string key, Stream content, S3UploadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DownloadAsync"/> operation downloads an object, or one range of its bytes, as a stream.
    /// </summary>
    /// <remarks>
    /// Dispose the returned <see cref="S3Download"/> to close the connection. When the object does not exist, AWS
    /// returns 404 if the caller has <c>s3:ListBucket</c> on the bucket, and 403 if it does not. Conditions that do
    /// not hold return 304 Not Modified or 412 Precondition Failed. An object in an archive storage class must be
    /// restored first. Needs the <c>s3:GetObject</c> permission, and <c>s3:GetObjectVersion</c> for a version.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3DownloadOptions"/> for a byte range, a version and conditions.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3Download"/> with the content and details of the object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, or the range is not valid.
    /// </exception>
    Task<S3Download> DownloadAsync(string bucketName, string key, S3DownloadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetPropertiesAsync"/> operation reads the properties and metadata of an object without
    /// downloading it.
    /// </summary>
    /// <remarks>
    /// AWS returns no error details for this request, only the status code: 404 when the object does not exist
    /// and the caller has <c>s3:ListBucket</c>, 403 otherwise. Needs the <c>s3:GetObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The <see cref="S3ObjectProperties"/> of the object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<S3ObjectProperties> GetPropertiesAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExistsAsync"/> operation checks whether an object exists.
    /// </summary>
    /// <remarks>
    /// AWS answers 404 both when the object and when its bucket does not exist, so both return <c>false</c>.
    /// Without <c>s3:ListBucket</c> on the bucket, AWS answers 403 for a missing object, and an
    /// <see cref="AwsServiceException"/> will be thrown. Needs the <c>s3:GetObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the object exists; otherwise <c>false</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<bool> ExistsAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAttributesAsync"/> operation reads the attributes AWS keeps for an object: its size,
    /// ETag, storage class, checksums and number of parts.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetObject</c> and <c>s3:GetObjectAttributes</c> permissions.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The <see cref="S3ObjectAttributes"/> of the object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<S3ObjectAttributes> GetAttributesAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CopyAsync"/> operation copies an object, within a bucket or to another bucket.
    /// </summary>
    /// <remarks>
    /// One copy handles objects up to 5 GB. By default the metadata, content headers and tags of the source are
    /// copied. Needs <c>s3:GetObject</c> on the source and <c>s3:PutObject</c> on the destination, and
    /// <c>s3:GetObjectTagging</c> and <c>s3:PutObjectTagging</c> to copy tags.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="sourceBucketName">
    /// The name of the bucket to copy from.
    /// </param>
    /// <param name="sourceKey">
    /// The key of the object to copy.
    /// </param>
    /// <param name="destinationBucketName">
    /// The name of the bucket to copy to. It can be the source bucket.
    /// </param>
    /// <param name="destinationKey">
    /// The key of the new object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CopyOptions"/> for the source version, conditions, metadata, tags and storage.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3CopyResult"/> with the ETag and version IDs.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A bucket name or key is not valid, or <paramref name="options"/> has more than 10 tags or a tag that is too
    /// long.
    /// </exception>
    Task<S3CopyResult> CopyAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="MoveAsync"/> operation moves or renames an object, by copying it and then deleting the
    /// original, as AWS does.
    /// </summary>
    /// <remarks>
    /// The move is not atomic. The ETag of the source is read first and both the copy and the delete must match
    /// it, so a write to the source during the move makes it fail with 412 instead of deleting new data. When the
    /// delete fails, the copy stays and an <see cref="AwsServiceException"/> will be thrown. Needs
    /// <c>s3:GetObject</c> and <c>s3:DeleteObject</c> on the source and <c>s3:PutObject</c> on the destination.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="sourceBucketName">
    /// The name of the bucket to copy from.
    /// </param>
    /// <param name="sourceKey">
    /// The key of the object to copy.
    /// </param>
    /// <param name="destinationBucketName">
    /// The name of the bucket to copy to. It can be the source bucket.
    /// </param>
    /// <param name="destinationKey">
    /// The key of the new object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CopyOptions"/> for the source version, conditions, metadata, tags and storage.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3CopyResult"/> for the object at its new key.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A bucket name or key is not valid, the destination is the source object, or <paramref name="options"/> has
    /// more than 10 tags or a tag that is too long.
    /// </exception>
    Task<S3CopyResult> MoveAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetMetadataAsync"/> operation replaces the user-defined metadata of an object.
    /// </summary>
    /// <remarks>
    /// AWS changes metadata only by copying the object onto itself, so this reads the object's content headers,
    /// storage class and encryption and keeps them. The object gets a new ETag, last-modified time and, in a
    /// versioned bucket, a new version. A write in between makes it fail with 412. Objects up to 5 GB. Needs
    /// <c>s3:GetObject</c> and <c>s3:PutObject</c>.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="metadata">
    /// The new user-defined metadata. It replaces all existing metadata.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3CopyResult"/> for the updated object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="metadata"/> is <c>null</c>.
    /// </exception>
    Task<S3CopyResult> SetMetadataAsync(string bucketName, string key, IDictionary<string, string> metadata,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAsync"/> operation deletes an object. It does nothing when the object does not exist.
    /// </summary>
    /// <remarks>
    /// In a bucket without versioning the object is deleted permanently. In a versioned bucket AWS adds a delete
    /// marker and keeps the earlier versions; set <see cref="S3DeleteOptions.VersionId"/> to delete one version
    /// permanently. Needs the <c>s3:DeleteObject</c> permission, and <c>s3:DeleteObjectVersion</c> for a version.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3DeleteOptions"/> for a version and a condition.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the object is deleted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task DeleteAsync(string bucketName, string key, S3DeleteOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteManyAsync"/> operation deletes many objects, sending up to 1,000 keys a request.
    /// </summary>
    /// <remarks>
    /// AWS reports each key separately, so some keys can fail while the rest are deleted; check
    /// <see cref="S3DeleteManyResult.Failed"/>. A key that does not exist counts as deleted. Needs the
    /// <c>s3:DeleteObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="keys">
    /// The keys of the objects.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3DeleteManyResult"/> with the keys that were deleted and the ones that failed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or one of <paramref name="keys"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keys"/> is <c>null</c>.
    /// </exception>
    Task<S3DeleteManyResult> DeleteManyAsync(string bucketName, IEnumerable<string> keys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="RestoreAsync"/> operation starts restoring an object from an archive storage class, such as
    /// S3 Glacier Flexible Retrieval or S3 Glacier Deep Archive, so it can be downloaded.
    /// </summary>
    /// <remarks>
    /// The restore runs in the background; check <see cref="S3ObjectProperties.RestoreInProgress"/>. The restored
    /// copy is kept for <paramref name="days"/> days. Needs the <c>s3:RestoreObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="days">
    /// How many days the restored copy is kept, from 1.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3RestoreOptions"/> for the speed of the restore and a version.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when AWS has accepted the restore.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="days"/> is less than 1.
    /// </exception>
    Task RestoreAsync(string bucketName, string key, int days, S3RestoreOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetObjectsAsync"/> operation lists the objects in a bucket, in key order. Objects are read
    /// from AWS one page at a time while the caller enumerates them.
    /// </summary>
    /// <remarks>
    /// Each page holds up to 1,000 objects. Needs the <c>s3:ListBucket</c> permission on the bucket.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="prefix">
    /// Optional prefix. Only keys that start with it are returned.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3ObjectDetails"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<S3ObjectDetails> GetObjectsAsync(string bucketName, string? prefix = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GenerateDownloadUrlAsync"/> operation creates a presigned URL that downloads one object
    /// until it expires.
    /// </summary>
    /// <remarks>
    /// Anyone who has the URL can download the object, so share it only with the intended user. The URL works
    /// with the permissions of the credentials that signed it, and it stops working when those credentials expire,
    /// even before <paramref name="expiresIn"/>. No request is sent to AWS.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="expiresIn">
    /// How long the URL works, from one second to seven days.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Uri"/> that downloads the object with an HTTP GET request.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="expiresIn"/> is shorter than one second or longer than seven days.
    /// </exception>
    Task<Uri> GenerateDownloadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GenerateUploadUrlAsync"/> operation creates a presigned URL that uploads one object until it
    /// expires.
    /// </summary>
    /// <remarks>
    /// Anyone who has the URL can upload to that key and replace an existing object, so share it only with the
    /// intended user. The URL works with the permissions of the credentials that signed it, and it stops working
    /// when those credentials expire, even before <paramref name="expiresIn"/>. No request is sent to AWS.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="expiresIn">
    /// How long the URL works, from one second to seven days.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Uri"/> that uploads the object with an HTTP PUT request.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="expiresIn"/> is shorter than one second or longer than seven days.
    /// </exception>
    Task<Uri> GenerateUploadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        CancellationToken cancellationToken = default);
}
