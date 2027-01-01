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
    /// Content below <see cref="S3TransferOptions.MultipartThreshold"/> goes in one request. Larger content, and
    /// content whose length is unknown, goes in parts that upload in parallel, up to 10,000 parts of 5 GiB; a failed
    /// upload in parts is aborted, so its parts are not stored. The caller owns the stream: it is not closed or
    /// rewound. Set <see cref="S3UploadOptions.Overwrite"/> to <c>false</c> to keep
    /// an existing object, or <see cref="S3UploadOptions.IfMatch"/> to replace only the version you read; AWS
    /// returns 412 Precondition Failed otherwise. Needs the <c>s3:PutObject</c> permission, and
    /// <c>s3:PutObjectTagging</c> when tags are set. An upload in parts also needs <c>s3:AbortMultipartUpload</c>.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="content">
    /// The content to upload, from its current position. It must be readable; its length does not need to be known.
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
    /// read or is longer than 10,000 parts of 5 GiB, or <paramref name="options"/> has invalid tags, conflicting
    /// conditions or invalid transfer options.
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
    /// The <see cref="DownloadToAsync"/> operation downloads an object to a file, in ranges downloaded in parallel.
    /// </summary>
    /// <remarks>
    /// Each range is <see cref="S3TransferOptions.PartSize"/> bytes, and
    /// <see cref="S3TransferOptions.MaximumConcurrency"/> ranges download at the same time. An existing file is
    /// replaced. Needs the <c>s3:GetObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="filePath">
    /// The path of the file to write.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3DownloadToOptions"/> for the version, a condition and the transfer.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the file is written.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="key"/> or <paramref name="filePath"/> is not valid, or
    /// <paramref name="options"/> has invalid transfer options.
    /// </exception>
    Task DownloadToAsync(string bucketName, string key, string filePath, S3DownloadToOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="OpenReadAsync"/> operation opens a stream that reads an object while ranges download in
    /// parallel ahead of it.
    /// </summary>
    /// <remarks>
    /// Use it to read a large object faster than <see cref="DownloadAsync"/>. Up to
    /// <see cref="S3TransferOptions.MaximumConcurrency"/> ranges of <see cref="S3TransferOptions.PartSize"/> bytes are
    /// held in memory. Dispose the returned <see cref="S3Download"/> to stop the download. Needs the
    /// <c>s3:GetObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3OpenReadOptions"/> for the version, a condition and the transfer.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3Download"/> whose content is read as it downloads.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, or <paramref name="options"/> has
    /// invalid transfer options.
    /// </exception>
    Task<S3Download> OpenReadAsync(string bucketName, string key, S3OpenReadOptions? options = null,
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
    /// The copy happens inside AWS; no content passes through the application. A source up to 5 GiB is copied in one
    /// request; a larger one is copied in parts, up to 10,000 parts of 5 GiB, each tied to the source's ETag so a
    /// source that changes fails the copy. By default the metadata, content headers and tags of the source are
    /// copied. Needs <c>s3:GetObject</c> on the source and <c>s3:PutObject</c> on the destination,
    /// <c>s3:GetObjectTagging</c> and <c>s3:PutObjectTagging</c> to copy tags, and <c>s3:AbortMultipartUpload</c> for
    /// a copy in parts.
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
    /// <c>s3:GetObject</c> and <c>s3:DeleteObject</c> on the source and <c>s3:PutObject</c> on the destination. A
    /// source larger than 5 GiB is copied in parts, as <see cref="CopyAsync"/> does.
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
    /// versioned bucket, a new version. A write in between makes it fail with 412. An object larger than 5 GiB is
    /// copied onto itself in parts, keeping its tags. Needs <c>s3:GetObject</c> and <c>s3:PutObject</c>, and
    /// <c>s3:GetObjectTagging</c>, <c>s3:PutObjectTagging</c> and <c>s3:AbortMultipartUpload</c> for an object larger
    /// than 5 GiB.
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
    /// The <see cref="GetObjectVersionsAsync"/> operation lists every version and delete marker of the objects in a
    /// bucket, page by page as they are read.
    /// </summary>
    /// <remarks>
    /// Versions of a key are listed newest first. Pass a version ID to <see cref="DownloadAsync"/> or
    /// <see cref="DeleteAsync"/> to read or remove that version; deleting a delete marker brings the object back.
    /// Needs the <c>s3:ListBucketVersions</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="prefix">
    /// Optional start of the keys to list, such as <c>invoices/</c>. When it is not set, every version is listed.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3ObjectVersionDetails"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<S3ObjectVersionDetails> GetObjectVersionsAsync(string bucketName, string? prefix = null,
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
    /// <param name="options">
    /// Optional <see cref="S3DownloadUrlOptions"/> for the version and the headers the download returns.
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
        S3DownloadUrlOptions? options = null, CancellationToken cancellationToken = default);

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
    /// <param name="options">
    /// Optional <see cref="S3UploadUrlOptions"/> for the content type and encryption, which the client must send as
    /// headers.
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
        S3UploadUrlOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GeneratePresignedPostAsync"/> operation creates a presigned HTML form upload: a URL and form
    /// fields a browser posts a file with, until it expires.
    /// </summary>
    /// <remarks>
    /// Unlike a presigned URL, the signed policy can limit the file's size with
    /// <see cref="S3PresignedPostOptions.MaximumSize"/> and fix its content type and metadata. The form posts
    /// <c>multipart/form-data</c> with every field of <see cref="S3PresignedPost.Fields"/>, then the file in a field
    /// named <c>file</c>, last. Anyone with the fields can upload to that key and replace an existing object. No
    /// request is sent to AWS; the upload works only while the signer has the <c>s3:PutObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="expiresIn">
    /// How long the form works, from one second to seven days.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3PresignedPostOptions"/> for the size range, content type and metadata.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3PresignedPost"/> with the URL and the fields to post.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, or <paramref name="options"/> has a
    /// negative size or a minimum above the maximum.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="expiresIn"/> is shorter than one second or longer than seven days.
    /// </exception>
    Task<S3PresignedPost> GeneratePresignedPostAsync(string bucketName, string key, TimeSpan expiresIn,
        S3PresignedPostOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="StartMultipartUploadAsync"/> operation starts an upload in parts, for content you send part by
    /// part yourself.
    /// </summary>
    /// <remarks>
    /// <see cref="UploadAsync"/> already uploads large content in parts. Use these operations to upload parts from
    /// several machines, to continue an upload after a restart, or to let browsers upload parts with
    /// <see cref="GenerateUploadPartUrlAsync"/>. Upload parts with <see cref="UploadPartAsync"/> or
    /// <see cref="CopyPartAsync"/>, then call <see cref="CompleteMultipartUploadAsync"/> or
    /// <see cref="AbortMultipartUploadAsync"/>: AWS charges for stored parts until one of them is called. Needs the
    /// <c>s3:PutObject</c> permission, and <c>s3:PutObjectTagging</c> when tags are set.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key the object gets when the upload is completed.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3MultipartUploadOptions"/> for content headers, metadata, tags, storage, encryption and
    /// checksums.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3MultipartUpload"/> to pass to the other operations of the upload.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, or <paramref name="options"/> has invalid
    /// tags.
    /// </exception>
    Task<S3MultipartUpload> StartMultipartUploadAsync(string bucketName, string key,
        S3MultipartUploadOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UploadPartAsync"/> operation uploads one part of an upload in parts.
    /// </summary>
    /// <remarks>
    /// Every part but the last is 5 MiB to 5 GiB; the last can be smaller. Uploading a part number again replaces that
    /// part. Keep the returned <see cref="S3UploadedPart"/> for <see cref="CompleteMultipartUploadAsync"/>. Needs the
    /// <c>s3:PutObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="partNumber">
    /// The number of the part, from 1 to 10,000. Parts are joined in this order.
    /// </param>
    /// <param name="content">
    /// The content of the part, from its current position. It must be readable and support seeking, because AWS needs
    /// the part's length before it is sent. The caller owns the stream: it is not closed.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3UploadedPart"/> with the part's ETag and checksums.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> is not valid, or <paramref name="content"/> cannot be read or seeked or is longer than
    /// 5 GiB.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> or <paramref name="content"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="partNumber"/> is not from 1 to 10,000.
    /// </exception>
    Task<S3UploadedPart> UploadPartAsync(S3MultipartUpload upload, int partNumber, Stream content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CopyPartAsync"/> operation copies an object, or a range of its bytes, as one part of an upload in
    /// parts, inside AWS.
    /// </summary>
    /// <remarks>
    /// Use it to copy an object larger than 5 GiB, or to build an object from parts of others. Needs the
    /// <c>s3:GetObject</c> permission on the source and <c>s3:PutObject</c> on the upload.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="partNumber">
    /// The number of the part, from 1 to 10,000.
    /// </param>
    /// <param name="sourceBucketName">
    /// The name of the bucket to copy from.
    /// </param>
    /// <param name="sourceKey">
    /// The key of the object to copy from.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CopyPartOptions"/> for the range, the source version and a source condition.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3UploadedPart"/> with the part's ETag and checksums.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/>, <paramref name="sourceBucketName"/> or <paramref name="sourceKey"/> is not valid, or
    /// <paramref name="options"/> has an invalid range.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="partNumber"/> is not from 1 to 10,000.
    /// </exception>
    Task<S3UploadedPart> CopyPartAsync(S3MultipartUpload upload, int partNumber, string sourceBucketName,
        string sourceKey, S3CopyPartOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CompleteMultipartUploadAsync"/> operation joins the uploaded parts into the object.
    /// </summary>
    /// <remarks>
    /// Parts are joined in order of part number; parts that were uploaded but not listed are deleted. By default an
    /// object with the same key is replaced. Needs the <c>s3:PutObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="parts">
    /// The parts that make up the object, each once.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CompleteMultipartUploadOptions"/> for conditions on an existing object.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3UploadResult"/> with the ETag and version ID of the new object.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> is not valid, <paramref name="parts"/> is empty, has more than 10,000 parts, a part
    /// twice or a part without an ETag, or <paramref name="options"/> has conflicting conditions.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> or <paramref name="parts"/> is <c>null</c>.
    /// </exception>
    Task<S3UploadResult> CompleteMultipartUploadAsync(S3MultipartUpload upload, IEnumerable<S3UploadedPart> parts,
        S3CompleteMultipartUploadOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="AbortMultipartUploadAsync"/> operation stops an upload in parts and deletes its parts. Nothing
    /// happens when the upload is already completed or aborted.
    /// </summary>
    /// <remarks>
    /// A part that is still uploading can be stored after the abort; abort again once every upload has finished.
    /// Needs the <c>s3:AbortMultipartUpload</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the upload is aborted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> is <c>null</c>.
    /// </exception>
    Task AbortMultipartUploadAsync(S3MultipartUpload upload, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetPartsAsync"/> operation lists the parts stored for an upload in parts, page by page as they
    /// are read.
    /// </summary>
    /// <remarks>
    /// Use it to continue an upload: skip the parts that are stored. Needs the <c>s3:ListMultipartUploadParts</c>
    /// permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3PartDetails"/>, in order of part number.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> is <c>null</c>.
    /// </exception>
    IAsyncEnumerable<S3PartDetails> GetPartsAsync(S3MultipartUpload upload,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetMultipartUploadsAsync"/> operation lists the uploads in parts that are neither completed nor
    /// aborted, page by page as they are read.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:ListBucketMultipartUploads</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="prefix">
    /// Optional start of the keys to list, such as <c>videos/</c>. When it is not set, every upload is listed.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3MultipartUpload"/>, with when each one started.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<S3MultipartUpload> GetMultipartUploadsAsync(string bucketName, string? prefix = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GenerateUploadPartUrlAsync"/> operation creates a presigned URL that uploads one part of an
    /// upload in parts with an HTTP PUT, until it expires.
    /// </summary>
    /// <remarks>
    /// Give it to a browser or another client so it uploads the part straight to AWS, then read the <c>ETag</c> header
    /// of the response to complete the upload. The browser needs a CORS rule that exposes <c>ETag</c>. Anyone with
    /// the URL can upload that part. Creating the URL sends no request; the URL works only while the signer has the
    /// <c>s3:PutObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="upload">
    /// The <see cref="S3MultipartUpload"/> returned by <see cref="StartMultipartUploadAsync"/>.
    /// </param>
    /// <param name="partNumber">
    /// The number of the part, from 1 to 10,000.
    /// </param>
    /// <param name="expiresIn">
    /// How long the URL works, from one second to seven days.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The presigned <see cref="Uri"/>, exactly as signed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="upload"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="upload"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="partNumber"/> is not from 1 to 10,000, or <paramref name="expiresIn"/> is not from one second
    /// to seven days.
    /// </exception>
    Task<Uri> GenerateUploadPartUrlAsync(S3MultipartUpload upload, int partNumber, TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UploadDirectoryAsync"/> operation uploads the files of a local directory as objects, in
    /// parallel.
    /// </summary>
    /// <remarks>
    /// Each file's key is <see cref="S3UploadDirectoryOptions.KeyPrefix"/> followed by its path relative to
    /// <paramref name="directoryPath"/>, with <c>/</c> between folders. Existing objects with the same keys are replaced.
    /// Large files upload in parts. Needs the <c>s3:PutObject</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="directoryPath">
    /// The local directory to upload.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3UploadDirectoryOptions"/> for the key prefix, the files to include, storage, encryption
    /// and the transfer.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The number of files uploaded.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="directoryPath"/> is not valid, or <paramref name="options"/> has
    /// no search pattern or invalid transfer options.
    /// </exception>
    /// <exception cref="DirectoryNotFoundException">
    /// <paramref name="directoryPath"/> does not exist.
    /// </exception>
    Task<long> UploadDirectoryAsync(string bucketName, string directoryPath, S3UploadDirectoryOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DownloadDirectoryAsync"/> operation downloads every object whose key starts with a prefix into
    /// a local directory, in parallel.
    /// </summary>
    /// <remarks>
    /// Each object's file path is its key without <paramref name="prefix"/>, under <paramref name="directoryPath"/>.
    /// Folders are created and existing files are replaced. Keys ending in <c>/</c>, which are folder placeholders,
    /// and a key equal to the prefix, which has no file name, are skipped. On a file system that ignores case, keys
    /// that differ only in case write the same file. A key that would lead outside
    /// <paramref name="directoryPath"/>, such as one with <c>..</c> segments, stops the download, because whoever can
    /// write to the bucket chooses its keys. Each object is downloaded only if it is unchanged since it was listed.
    /// Needs the <c>s3:ListBucket</c> and <c>s3:GetObject</c> permissions.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="prefix">
    /// The start of the keys to download, such as <c>reports/2026/</c>. An empty string downloads the whole bucket.
    /// </param>
    /// <param name="directoryPath">
    /// The local directory to write to.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3DownloadDirectoryOptions"/> for the transfer.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The number of files downloaded.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="directoryPath"/> is not valid, or <paramref name="options"/> has
    /// invalid transfer options.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="prefix"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A key leads outside <paramref name="directoryPath"/>.
    /// </exception>
    Task<long> DownloadDirectoryAsync(string bucketName, string prefix, string directoryPath,
        S3DownloadDirectoryOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="AbortMultipartUploadsAsync"/> operation aborts every unfinished upload in parts that started
    /// before a time, and deletes its stored parts.
    /// </summary>
    /// <remarks>
    /// AWS charges for the parts of an upload that was never completed or aborted. A lifecycle rule can abort them
    /// automatically; this operation does it now. Needs the <c>s3:ListBucketMultipartUploads</c> and
    /// <c>s3:AbortMultipartUpload</c> permissions.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="initiatedBefore">
    /// Uploads that started before this time are aborted.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the uploads are aborted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task AbortMultipartUploadsAsync(string bucketName, DateTimeOffset initiatedBefore,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTagsAsync"/> operation returns the tags of an object.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetObjectTagging</c> permission, and <c>s3:GetObjectVersionTagging</c> for a version.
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
    /// The tags by key; empty when the object has none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetTagsAsync"/> operation replaces every tag of an object.
    /// </summary>
    /// <remarks>
    /// An object has up to 10 tags, keys up to 128 characters and values up to 256. The object is not copied, so
    /// its ETag and last-modified time stay the same. Needs the <c>s3:PutObjectTagging</c> permission, and
    /// <c>s3:PutObjectVersionTagging</c> for a version.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="tags">
    /// The tags the object gets. An empty dictionary removes every tag.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the tags are replaced.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid, or <paramref name="tags"/> breaks the
    /// tag limits.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="tags"/> is <c>null</c>.
    /// </exception>
    Task SetTagsAsync(string bucketName, string key, IDictionary<string, string> tags, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteTagsAsync"/> operation removes every tag of an object.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:DeleteObjectTagging</c> permission, and <c>s3:DeleteObjectVersionTagging</c> for a version.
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
    /// A <see cref="Task"/> that completes when the tags are removed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task DeleteTagsAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAccessControlListAsync"/> operation returns the access control list (ACL) of an object.
    /// </summary>
    /// <remarks>
    /// AWS recommends keeping ACLs turned off, the default for new buckets since April 2023, and granting access with
    /// policies. Needs the <c>s3:GetObjectAcl</c> permission, and <c>s3:GetObjectVersionAcl</c> for a version.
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
    /// The <see cref="S3AccessControlList"/> with the owner and grants.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<S3AccessControlList> GetAccessControlListAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAccessControlListAsync(string, string, S3CannedACL, string, CancellationToken)"/> operation
    /// replaces the access control list (ACL) of an object with a canned ACL, such as
    /// <see cref="S3CannedACL.BucketOwnerFullControl"/>.
    /// </summary>
    /// <remarks>
    /// A bucket with ACLs turned off, the default, rejects it with 400 <c>AccessControlListNotSupported</c>. Needs the
    /// <c>s3:PutObjectAcl</c> permission, and <c>s3:PutObjectVersionAcl</c> for a version.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="cannedAcl">
    /// The <see cref="S3CannedACL"/> to apply.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the ACL is replaced.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cannedAcl"/> is <c>null</c>.
    /// </exception>
    Task SetAccessControlListAsync(string bucketName, string key, S3CannedACL cannedAcl, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAccessControlListAsync(string, string, S3AccessControlList, string, CancellationToken)"/>
    /// operation replaces the access control list (ACL) of an object with an owner and grants.
    /// </summary>
    /// <remarks>
    /// A bucket with ACLs turned off, the default, rejects it with 400 <c>AccessControlListNotSupported</c>. Needs
    /// the <c>s3:PutObjectAcl</c> permission, and <c>s3:PutObjectVersionAcl</c> for a version.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="accessControlList">
    /// The <see cref="S3AccessControlList"/> with the owner and the grants.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the ACL is replaced.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="accessControlList"/> is <c>null</c>.
    /// </exception>
    Task SetAccessControlListAsync(string bucketName, string key, S3AccessControlList accessControlList,
        string? versionId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetLegalHoldAsync"/> operation returns whether an object version is under an S3 Object Lock
    /// legal hold.
    /// </summary>
    /// <remarks>
    /// The bucket must have Object Lock; otherwise AWS returns 400. Needs the <c>s3:GetObjectLegalHold</c> permission.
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
    /// <c>true</c> when the legal hold is on; <c>false</c> when it is off or was never set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<bool> GetLegalHoldAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetLegalHoldAsync"/> operation turns an S3 Object Lock legal hold on or off for an object
    /// version.
    /// </summary>
    /// <remarks>
    /// A version under a legal hold cannot be deleted or overwritten until the hold is turned off, whatever its
    /// retention. The bucket must have Object Lock. Needs the <c>s3:PutObjectLegalHold</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to turn the legal hold on, <c>false</c> to turn it off.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the legal hold is set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task SetLegalHoldAsync(string bucketName, string key, bool enabled, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetRetentionAsync"/> operation returns the S3 Object Lock retention of an object version.
    /// </summary>
    /// <remarks>
    /// The bucket must have Object Lock; otherwise AWS returns 400. Needs the <c>s3:GetObjectRetention</c> permission.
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
    /// The <see cref="S3ObjectRetention"/>, or <c>null</c> when the version has none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<S3ObjectRetention?> GetRetentionAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetRetentionAsync"/> operation protects an object version from being deleted or overwritten
    /// until a time, with S3 Object Lock.
    /// </summary>
    /// <remarks>
    /// Retention can be extended at any time. Shortening or removing governance retention needs
    /// <paramref name="bypassGovernanceRetention"/> and the <c>s3:BypassGovernanceRetention</c> permission; compliance
    /// retention can never be shortened. The bucket must have Object Lock. Needs the <c>s3:PutObjectRetention</c>
    /// permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="retention">
    /// The <see cref="S3ObjectRetention"/> with the mode and the end of the protection.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="bypassGovernanceRetention">
    /// Whether to change governance retention that would otherwise block the change.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the retention is set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="retention"/> or its mode is <c>null</c>.
    /// </exception>
    Task SetRetentionAsync(string bucketName, string key, S3ObjectRetention retention, string? versionId = null,
        bool bypassGovernanceRetention = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAnnotationAsync"/> operation attaches an annotation, a named payload, to an object version,
    /// or replaces the annotation with that name.
    /// </summary>
    /// <remarks>
    /// An annotation has 1 byte to 1 MiB, and an object up to 1,000 annotations. A name has 1 to 512 letters, digits,
    /// underscores, periods and hyphens, such as <c>ml.sentiment</c>, and cannot start with <c>aws</c> or <c>s3</c>.
    /// Replacing an annotation does not create an object version. It is encrypted like its object. Directory buckets
    /// and objects encrypted with customer-provided keys have none. Needs the <c>s3:PutObjectAnnotation</c>
    /// permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="name">
    /// The name of the annotation.
    /// </param>
    /// <param name="content">
    /// The payload, 1 byte to 1 MiB.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the annotation is stored.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="key"/> or <paramref name="name"/> is not valid, or
    /// <paramref name="content"/> is empty or larger than 1 MiB.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="content"/> is <c>null</c>.
    /// </exception>
    Task SetAnnotationAsync(string bucketName, string key, string name, byte[] content, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAnnotationAsync"/> operation returns an annotation of an object version with its payload.
    /// </summary>
    /// <remarks>
    /// When the annotation does not exist, AWS returns 404. Needs the <c>s3:GetObjectAnnotation</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="name">
    /// The name of the annotation.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The <see cref="S3Annotation"/> with its payload.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="key"/> or <paramref name="name"/> is not valid.
    /// </exception>
    Task<S3Annotation> GetAnnotationAsync(string bucketName, string key, string name, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAnnotationAsync"/> operation removes an annotation from an object version.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:DeleteObjectAnnotation</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="name">
    /// The name of the annotation.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the annotation is removed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="key"/> or <paramref name="name"/> is not valid.
    /// </exception>
    Task DeleteAnnotationAsync(string bucketName, string key, string name, string? versionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAnnotationsAsync"/> operation lists the annotations of an object version, without their
    /// payloads, page by page as they are read.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:ListObjectAnnotations</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="prefix">
    /// Optional start of the names to list. When it is not set, every annotation is listed.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3AnnotationDetails"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    IAsyncEnumerable<S3AnnotationDetails> GetAnnotationsAsync(string bucketName, string key, string? prefix = null,
        string? versionId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="RenameAsync"/> operation renames an object in a directory bucket, in one atomic step.
    /// </summary>
    /// <remarks>
    /// Only directory buckets, which use the S3 Express One Zone storage class, can rename; in a general purpose
    /// bucket use <see cref="MoveAsync"/>. By default an object with the new name is replaced. Needs the
    /// <c>s3express:CreateSession</c> permission on the bucket; the AWS SDK opens the session.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the directory bucket.
    /// </param>
    /// <param name="sourceKey">
    /// The current key of the object.
    /// </param>
    /// <param name="destinationKey">
    /// The new key of the object.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3RenameOptions"/> for conditions on either name.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the object is renamed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="sourceKey"/> or <paramref name="destinationKey"/> is not valid,
    /// or <paramref name="options"/> has conflicting conditions.
    /// </exception>
    Task RenameAsync(string bucketName, string sourceKey, string destinationKey, S3RenameOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateEncryptionAsync"/> operation re-encrypts an existing object with an AWS KMS key, without
    /// copying it.
    /// </summary>
    /// <remarks>
    /// Use it to move an object from SSE-S3 to SSE-KMS, to turn on S3 Bucket Keys, or to rotate to another KMS key.
    /// The object keeps its ETag, metadata, storage class and dates. General purpose buckets only. Needs the
    /// <c>s3:UpdateObjectEncryption</c> permission and access to the KMS key.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="kmsKeyArn">
    /// The ARN of the AWS KMS key that encrypts the object.
    /// </param>
    /// <param name="bucketKeyEnabled">
    /// Whether to use an S3 Bucket Key, which lowers the number of requests to AWS KMS.
    /// </param>
    /// <param name="versionId">
    /// Optional version of the object. When it is not set, the current version is used.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the object is re-encrypted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/>, <paramref name="key"/> or <paramref name="kmsKeyArn"/> is not valid.
    /// </exception>
    Task UpdateEncryptionAsync(string bucketName, string key, string kmsKeyArn, bool bucketKeyEnabled = false,
        string? versionId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTorrentAsync"/> operation returns a BitTorrent file for an object.
    /// </summary>
    /// <remarks>
    /// Only objects under 5 GB in general purpose buckets, not encrypted with customer-provided keys. Needs the
    /// <c>s3:GetObjectTorrent</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="key">
    /// The key of the object.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The bytes of the <c>.torrent</c> file.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="key"/> is not valid.
    /// </exception>
    Task<byte[]> GetTorrentAsync(string bucketName, string key, CancellationToken cancellationToken = default);
}
