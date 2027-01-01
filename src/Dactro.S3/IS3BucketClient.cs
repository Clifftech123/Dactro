namespace Dactro.S3;

/// <summary>
/// Creates, lists and deletes Amazon S3 buckets, and reads and changes their settings: versioning, tags, policy, CORS,
/// lifecycle, encryption, public access, ownership, website, logging, notifications, replication, Object Lock, reports
/// and S3 Metadata.
/// </summary>
/// <remarks>
/// Register it with <c>AddS3()</c>. The guide is at https://github.com/Clifftech123/Dactro/blob/main/docs/s3.md.
/// Settings with many options use the AWS SDK's own types, such as <see cref="LifecycleRule"/>. When AWS returns an
/// error, an <see cref="AwsServiceException"/> will be thrown with the status code, error code and request ID.
/// </remarks>
public interface IS3BucketClient
{
    /// <summary>
    /// The <see cref="CreateAsync"/> operation creates a general purpose bucket in the AWS Region the client is
    /// configured for.
    /// </summary>
    /// <remarks>
    /// Bucket names are global: AWS returns 409 <c>BucketAlreadyExists</c> when another account has the name, and
    /// <c>BucketAlreadyOwnedByYou</c> when you have it, except in us-east-1, where creating it again succeeds. A
    /// name in the account regional namespace ends with your account ID, the Region and <c>-an</c>. A new bucket
    /// blocks public access, has ACLs turned off and encrypts objects with SSE-S3. Needs the <c>s3:CreateBucket</c>
    /// permission, and <c>s3:PutBucketObjectLockConfiguration</c>, <c>s3:PutBucketVersioning</c>,
    /// <c>s3:PutBucketOwnershipControls</c> or <c>s3:TagResource</c> for the settings in
    /// <paramref name="options"/>. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CreateBucketOptions"/> for Object Lock, object ownership, the namespace and tags.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> does not follow the bucket naming rules, or <paramref name="options"/> has
    /// more than 50 tags or an invalid tag.
    /// </exception>
    Task CreateAsync(string bucketName, S3CreateBucketOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CreateIfNotExistsAsync"/> operation creates a general purpose bucket unless you already have
    /// it.
    /// </summary>
    /// <remarks>
    /// It first looks for the name among your own buckets, because in us-east-1 creating a bucket you own again
    /// succeeds and resets its ACLs. A bucket of another account is never treated as yours, even one that grants
    /// you access: its name throws 409 <c>BucketAlreadyExists</c>. Needs the <c>s3:ListAllMyBuckets</c> permission
    /// and those of <see cref="CreateAsync"/>. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="S3CreateBucketOptions"/> for Object Lock, object ownership, the namespace and tags.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the bucket was created; <c>false</c> when you already had it.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> does not follow the bucket naming rules, or <paramref name="options"/> has
    /// more than 50 tags or an invalid tag.
    /// </exception>
    Task<bool> CreateIfNotExistsAsync(string bucketName, S3CreateBucketOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CreateDirectoryBucketAsync"/> operation creates a directory bucket, which keeps objects in
    /// one Availability Zone or Local Zone for S3 Express One Zone.
    /// </summary>
    /// <remarks>
    /// The zone comes from the name, which is <c>base-name--zone-id--x-s3</c>, such as <c>logs--use1-az4--x-s3</c>.
    /// The client must be configured for the Region of that zone. Needs the <c>s3express:CreateBucket</c>
    /// permission. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="locationType">
    /// Optional <see cref="LocationType"/>: <see cref="LocationType.AvailabilityZone"/>, the default, or
    /// <see cref="LocationType.LocalZone"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not a directory bucket name.
    /// </exception>
    Task CreateDirectoryBucketAsync(string bucketName, LocationType? locationType = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAsync"/> operation deletes a bucket. A bucket that does not exist is ignored.
    /// </summary>
    /// <remarks>
    /// The bucket must be empty, with every object version and delete marker gone: AWS returns 409
    /// <c>BucketNotEmpty</c> otherwise. Needs the <c>s3:DeleteBucket</c> permission, or
    /// <c>s3express:DeleteBucket</c> for a directory bucket. A <see cref="AwsServiceException"/> will be thrown if
    /// a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExistsAsync"/> operation returns whether a bucket exists.
    /// </summary>
    /// <remarks>
    /// Only 404 Not Found means it does not exist. A bucket that exists but that you cannot read returns 403
    /// Forbidden, which throws. Needs the <c>s3:ListBucket</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the bucket exists; <c>false</c> when it does not.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<bool> ExistsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetRegionAsync"/> operation returns the AWS Region of a bucket.
    /// </summary>
    /// <remarks>
    /// It uses HEAD Bucket, which AWS recommends over the older GET Bucket location. Needs the <c>s3:ListBucket</c>
    /// permission. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The Region code, such as <c>eu-west-1</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<string> GetRegionAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetBucketsAsync"/> operation lists the general purpose buckets of the account, a page at a
    /// time as you read them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:ListAllMyBuckets</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="prefix">
    /// Optional text that the bucket names start with.
    /// </param>
    /// <param name="region">
    /// Optional AWS Region to list buckets from, such as <c>eu-west-1</c>. By default buckets from every Region are
    /// listed.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3BucketDetails"/>, sorted by name.
    /// </returns>
    IAsyncEnumerable<S3BucketDetails> GetBucketsAsync(string? prefix = null, string? region = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetDirectoryBucketsAsync"/> operation lists the directory buckets of the account in the
    /// Region the client is configured for.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3express:ListAllMyDirectoryBuckets</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="S3BucketDetails"/>.
    /// </returns>
    IAsyncEnumerable<S3BucketDetails> GetDirectoryBucketsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetVersioningAsync"/> operation returns whether a bucket keeps object versions, and whether
    /// deleting a version needs MFA.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketVersioning</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3BucketVersioningConfig"/>, with the status <see cref="VersionStatus.Off"/> when versioning
    /// was never turned on.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<S3BucketVersioningConfig> GetVersioningAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetVersioningAsync"/> operation turns object versions on or suspends them.
    /// </summary>
    /// <remarks>
    /// Once on, versioning cannot be turned off, only suspended: versions already stored are kept. Changing MFA
    /// delete needs the root user and its MFA device in <paramref name="mfaCodes"/>. Needs the
    /// <c>s3:PutBucketVersioning</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="versioning">
    /// The <see cref="S3BucketVersioningConfig"/>, with the status <see cref="VersionStatus.Enabled"/> or
    /// <see cref="VersionStatus.Suspended"/>.
    /// </param>
    /// <param name="mfaCodes">
    /// Optional <see cref="MfaCodes"/>: the serial number and current code of the MFA device, to change MFA delete.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="versioning"/> has a status other than
    /// <see cref="VersionStatus.Enabled"/> or <see cref="VersionStatus.Suspended"/>.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="versioning"/> is <c>null</c>.
    /// </exception>
    Task SetVersioningAsync(string bucketName, S3BucketVersioningConfig versioning, MfaCodes? mfaCodes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTagsAsync"/> operation returns the tags of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketTagging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IReadOnlyDictionary{TKey, TValue}"/> of the tags by key; empty when the bucket has none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetTagsAsync"/> operation replaces every tag of a bucket. An empty dictionary deletes them.
    /// </summary>
    /// <remarks>
    /// A bucket has at most 50 tags. Keys starting with <c>aws:</c> are reserved. Needs the
    /// <c>s3:PutBucketTagging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="tags">
    /// The tags, at most 50. A key has 1 to 128 characters and a value at most 256.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="tags"/> has more than 50 tags or an invalid
    /// tag.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="tags"/> is <c>null</c>.
    /// </exception>
    Task SetTagsAsync(string bucketName, IDictionary<string, string> tags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteTagsAsync"/> operation deletes every tag of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketTagging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteTagsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetPolicyAsync"/> operation returns the bucket policy as JSON.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketPolicy</c> permission, and the caller must belong to the account that owns the
    /// bucket. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// The policy as JSON text, or <c>null</c> when the bucket has none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<string?> GetPolicyAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetPolicyAsync"/> operation replaces the bucket policy.
    /// </summary>
    /// <remarks>
    /// A policy is at most 20 KB. While Block Public Access is on, AWS rejects a policy that grants public access
    /// with 403. Needs the <c>s3:PutBucketPolicy</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="policy">
    /// The policy as JSON.
    /// </param>
    /// <param name="confirmRemoveSelfBucketAccess">
    /// Whether to accept a policy that takes away your own right to change the policy later.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="policy"/> is empty or larger than 20 KB.
    /// </exception>
    Task SetPolicyAsync(string bucketName, string policy, bool confirmRemoveSelfBucketAccess = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeletePolicyAsync"/> operation deletes the bucket policy.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:DeleteBucketPolicy</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeletePolicyAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="IsPolicyPublicAsync"/> operation returns whether the bucket policy makes the bucket public.
    /// </summary>
    /// <remarks>
    /// ACLs and access points are not considered. Needs the <c>s3:GetBucketPolicyStatus</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the policy grants public access; <c>false</c> when it does not, or the bucket has no
    /// policy.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<bool> IsPolicyPublicAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetCorsAsync"/> operation returns the cross-origin resource sharing (CORS) rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketCORS</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="CORSConfiguration"/> with the cross-origin resource sharing (CORS) rules, or <c>null</c> when
    /// it was never set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<CORSConfiguration?> GetCorsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetCorsAsync"/> operation replaces the CORS rules of a bucket, which let web pages on other
    /// origins call it.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketCORS</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cors">
    /// The <see cref="CORSConfiguration"/>, with 1 to 100 rules.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="cors"/> has no rules or more than 100.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cors"/> is <c>null</c>.
    /// </exception>
    Task SetCorsAsync(string bucketName, CORSConfiguration cors, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteCorsAsync"/> operation deletes the CORS rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketCORS</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteCorsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetLifecycleAsync"/> operation returns the lifecycle rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetLifecycleConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3BucketLifecycle"/> with the lifecycle rules, or <c>null</c> when the bucket has none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<S3BucketLifecycle?> GetLifecycleAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetLifecycleAsync"/> operation replaces the lifecycle rules of a bucket, which move objects
    /// to other storage classes and expire them.
    /// </summary>
    /// <remarks>
    /// AWS applies new rules within about a day. Needs the <c>s3:PutLifecycleConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="lifecycle">
    /// The <see cref="S3BucketLifecycle"/>, with 1 to 1,000 rules.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="lifecycle"/> has no rules or more than 1,000.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="lifecycle"/> is <c>null</c>.
    /// </exception>
    Task SetLifecycleAsync(string bucketName, S3BucketLifecycle lifecycle,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteLifecycleAsync"/> operation deletes the lifecycle rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutLifecycleConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteLifecycleAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetEncryptionAsync"/> operation returns the default encryption of a bucket.
    /// </summary>
    /// <remarks>
    /// Every bucket encrypts new objects; SSE-S3 is the default. Needs the <c>s3:GetEncryptionConfiguration</c>
    /// permission. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="ServerSideEncryptionConfiguration"/> with the default encryption, or <c>null</c> when none is
    /// set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<ServerSideEncryptionConfiguration?> GetEncryptionAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetEncryptionAsync"/> operation sets how a bucket encrypts new objects that do not ask for an
    /// encryption.
    /// </summary>
    /// <remarks>
    /// Objects already stored keep their encryption. With SSE-KMS the caller also needs <c>kms:GenerateDataKey</c>
    /// and <c>kms:Decrypt</c> on the key. Needs the <c>s3:PutEncryptionConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="encryption">
    /// The <see cref="ServerSideEncryptionConfiguration"/>, with one rule.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="encryption"/> has no rule.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="encryption"/> is <c>null</c>.
    /// </exception>
    Task SetEncryptionAsync(string bucketName, ServerSideEncryptionConfiguration encryption,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteEncryptionAsync"/> operation resets the default encryption of a bucket to SSE-S3.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutEncryptionConfiguration</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteEncryptionAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetPublicAccessBlockAsync"/> operation returns the Block Public Access settings of a bucket.
    /// </summary>
    /// <remarks>
    /// Account-level settings also apply, and are not included. Needs the <c>s3:GetBucketPublicAccessBlock</c>
    /// permission. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="PublicAccessBlockConfiguration"/> with the Block Public Access settings, or <c>null</c> when it
    /// was never set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<PublicAccessBlockConfiguration?> GetPublicAccessBlockAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetPublicAccessBlockAsync"/> operation replaces the Block Public Access settings of a bucket.
    /// </summary>
    /// <remarks>
    /// A setting left unset is turned off. Needs the <c>s3:PutBucketPublicAccessBlock</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="publicAccessBlock">
    /// The <see cref="PublicAccessBlockConfiguration"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="publicAccessBlock"/> is <c>null</c>.
    /// </exception>
    Task SetPublicAccessBlockAsync(string bucketName, PublicAccessBlockConfiguration publicAccessBlock,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeletePublicAccessBlockAsync"/> operation turns off every Block Public Access setting of a
    /// bucket.
    /// </summary>
    /// <remarks>
    /// Account-level settings still apply. Needs the <c>s3:PutBucketPublicAccessBlock</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeletePublicAccessBlockAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetObjectOwnershipAsync"/> operation returns the object ownership setting of a bucket.
    /// </summary>
    /// <remarks>
    /// The setting says who owns new objects. <see cref="ObjectOwnership.BucketOwnerEnforced"/>, the default, also
    /// turns off ACLs. Needs the <c>s3:GetBucketOwnershipControls</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ObjectOwnership"/> with the object ownership setting, or <c>null</c> when it was never set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<ObjectOwnership?> GetObjectOwnershipAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetObjectOwnershipAsync"/> operation sets who owns the objects written to a bucket.
    /// </summary>
    /// <remarks>
    /// Any setting other than <see cref="ObjectOwnership.BucketOwnerEnforced"/> turns ACLs back on. Needs the
    /// <c>s3:PutBucketOwnershipControls</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="objectOwnership">
    /// The <see cref="ObjectOwnership"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="objectOwnership"/> is <c>null</c>.
    /// </exception>
    Task SetObjectOwnershipAsync(string bucketName, ObjectOwnership objectOwnership,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteObjectOwnershipAsync"/> operation removes the object ownership setting of a bucket, so
    /// objects belong to the account that writes them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketOwnershipControls</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteObjectOwnershipAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAccessControlListAsync"/> operation returns the owner and the access control list (ACL) of
    /// a bucket.
    /// </summary>
    /// <remarks>
    /// AWS recommends bucket policies instead of ACLs, which are off by default. Needs the <c>s3:GetBucketAcl</c>
    /// permission. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3AccessControlList"/> with the owner and the grants.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<S3AccessControlList> GetAccessControlListAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAccessControlListAsync(string, S3CannedACL, CancellationToken)"/> operation replaces the
    /// ACL of a bucket with a canned ACL.
    /// </summary>
    /// <remarks>
    /// A bucket with ACLs turned off, the default, rejects it with 400 <c>AccessControlListNotSupported</c>. Needs
    /// the <c>s3:PutBucketAcl</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cannedAcl">
    /// The <see cref="S3CannedACL"/>, such as <see cref="S3CannedACL.Private"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="cannedAcl"/> is <c>null</c>.
    /// </exception>
    Task SetAccessControlListAsync(string bucketName, S3CannedACL cannedAcl,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAccessControlListAsync(string, S3AccessControlList, CancellationToken)"/> operation
    /// replaces the ACL of a bucket with the grants given.
    /// </summary>
    /// <remarks>
    /// A bucket with ACLs turned off, the default, rejects it with 400 <c>AccessControlListNotSupported</c>. Needs
    /// the <c>s3:PutBucketAcl</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="accessControlList">
    /// The <see cref="S3AccessControlList"/> with the owner and every grant.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="accessControlList"/> is <c>null</c>.
    /// </exception>
    Task SetAccessControlListAsync(string bucketName, S3AccessControlList accessControlList,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetWebsiteAsync"/> operation returns the static website settings of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketWebsite</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="WebsiteConfiguration"/> with the static website settings, or <c>null</c> when it was never set.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<WebsiteConfiguration?> GetWebsiteAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetWebsiteAsync"/> operation serves a bucket as a static website, or redirects every request
    /// to another host.
    /// </summary>
    /// <remarks>
    /// The website endpoint is HTTP only and needs public read access to the objects. Needs the
    /// <c>s3:PutBucketWebsite</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="website">
    /// The <see cref="WebsiteConfiguration"/>, with an index document or a redirect for every request.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="website"/> has both or neither of an index
    /// document and a redirect for every request.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="website"/> is <c>null</c>.
    /// </exception>
    Task SetWebsiteAsync(string bucketName, WebsiteConfiguration website,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteWebsiteAsync"/> operation stops serving a bucket as a website.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:DeleteBucketWebsite</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteWebsiteAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetLoggingAsync"/> operation returns the server access logging settings of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketLogging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3BucketLoggingConfig"/> with the server access logging settings, or <c>null</c> when logging
    /// is off.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<S3BucketLoggingConfig?> GetLoggingAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetLoggingAsync"/> operation turns on server access logs, written to another bucket in the
    /// same Region and account.
    /// </summary>
    /// <remarks>
    /// The target bucket needs a policy that lets <c>logging.s3.amazonaws.com</c> write to it. Needs the
    /// <c>s3:PutBucketLogging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a failure
    /// occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="logging">
    /// The <see cref="S3BucketLoggingConfig"/>, with the target bucket and an optional key prefix.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="logging"/> has no target bucket.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="logging"/> is <c>null</c>.
    /// </exception>
    Task SetLoggingAsync(string bucketName, S3BucketLoggingConfig logging,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteLoggingAsync"/> operation turns off server access logs.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketLogging</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteLoggingAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetNotificationsAsync"/> operation returns where a bucket sends event notifications.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketNotification</c> permission. A <see cref="AwsServiceException"/> will be thrown if
    /// a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="S3BucketNotifications"/> with every destination; empty when there are none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<S3BucketNotifications> GetNotificationsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetNotificationsAsync"/> operation replaces every event notification of a bucket.
    /// </summary>
    /// <remarks>
    /// AWS sends a test message to each new topic, queue and function unless
    /// <paramref name="skipDestinationValidation"/> is <c>true</c>, and each one needs a policy that lets S3 send
    /// to it. Needs the <c>s3:PutBucketNotification</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="notifications">
    /// The <see cref="S3BucketNotifications"/>.
    /// </param>
    /// <param name="skipDestinationValidation">
    /// Whether to skip checking that S3 can send to each destination.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="notifications"/> is <c>null</c>.
    /// </exception>
    Task SetNotificationsAsync(string bucketName, S3BucketNotifications notifications,
        bool skipDestinationValidation = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteNotificationsAsync"/> operation removes every event notification of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketNotification</c> permission. A <see cref="AwsServiceException"/> will be thrown if
    /// a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteNotificationsAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetReplicationAsync"/> operation returns the replication rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetReplicationConfiguration</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="ReplicationConfiguration"/> with the replication rules, or <c>null</c> when the bucket has
    /// none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<ReplicationConfiguration?> GetReplicationAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetReplicationAsync"/> operation replaces the replication rules of a bucket, which copy new
    /// objects to other buckets.
    /// </summary>
    /// <remarks>
    /// Both buckets need versioning. Needs the <c>s3:PutReplicationConfiguration</c> and <c>iam:PassRole</c>
    /// permissions. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="replication">
    /// The <see cref="ReplicationConfiguration"/>, with the IAM role S3 uses and 1 to 1,000 rules.
    /// </param>
    /// <param name="objectLockToken">
    /// Optional token from AWS Support, needed to turn on replication for an existing bucket with Object Lock.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="replication"/> has no role, no rules or more
    /// than 1,000.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="replication"/> is <c>null</c>.
    /// </exception>
    Task SetReplicationAsync(string bucketName, ReplicationConfiguration replication, string? objectLockToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteReplicationAsync"/> operation deletes the replication rules of a bucket.
    /// </summary>
    /// <remarks>
    /// Objects already copied stay. Needs the <c>s3:PutReplicationConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteReplicationAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetRequesterPaysAsync"/> operation returns whether the requester pays for requests and
    /// downloads instead of the bucket owner.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketRequestPayment</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the requester pays; <c>false</c> when the bucket owner does.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<bool> GetRequesterPaysAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetRequesterPaysAsync"/> operation sets whether the requester pays for requests and
    /// downloads.
    /// </summary>
    /// <remarks>
    /// Requests must then confirm they pay, and anonymous requests are refused. Needs the
    /// <c>s3:PutBucketRequestPayment</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="enabled">
    /// Whether the requester pays.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task SetRequesterPaysAsync(string bucketName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTransferAccelerationAsync"/> operation returns whether Transfer Acceleration is on.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetAccelerateConfiguration</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when it is on.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<bool> GetTransferAccelerationAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetTransferAccelerationAsync"/> operation turns Transfer Acceleration on or suspends it,
    /// which sends transfers through CloudFront edge locations.
    /// </summary>
    /// <remarks>
    /// Clients then need the accelerate endpoint, set with <c>UseAccelerateEndpoint</c> on
    /// <see cref="AmazonS3Config"/>. The bucket name cannot contain periods. Needs the
    /// <c>s3:PutAccelerateConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="enabled">
    /// Whether Transfer Acceleration is on.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task SetTransferAccelerationAsync(string bucketName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetDefaultStorageClassAsync"/> operation returns the storage class for new objects that do
    /// not name one.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketDefaultStorageClass</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BucketDefaultStorageClass"/>, such as <see cref="BucketDefaultStorageClass.STANDARD"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<BucketDefaultStorageClass?> GetDefaultStorageClassAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetDefaultStorageClassAsync"/> operation sets the storage class for new objects that do not
    /// name one.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketDefaultStorageClass</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="storageClass">
    /// The <see cref="BucketDefaultStorageClass"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="storageClass"/> is <c>null</c>.
    /// </exception>
    Task SetDefaultStorageClassAsync(string bucketName, BucketDefaultStorageClass storageClass,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAbacAsync"/> operation returns whether attribute-based access control (ABAC) is on, so IAM
    /// policies can use the bucket's tags.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketABAC</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when it is on.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<bool> GetAbacAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAbacAsync"/> operation turns attribute-based access control (ABAC) on or off.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutBucketABAC</c> permission. A <see cref="AwsServiceException"/> will be thrown if a
    /// failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="enabled">
    /// Whether ABAC is on.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task SetAbacAsync(string bucketName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetObjectLockAsync"/> operation returns the Object Lock settings and default retention of a
    /// bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketObjectLockConfiguration</c> permission. A <see cref="AwsServiceException"/> will be
    /// thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ObjectLockConfiguration"/> with the Object Lock settings and default retention, or <c>null</c>
    /// when Object Lock is off.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<ObjectLockConfiguration?> GetObjectLockAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetObjectLockAsync"/> operation turns on Object Lock, or sets the default retention for new
    /// objects.
    /// </summary>
    /// <remarks>
    /// Object Lock needs versioning and cannot be turned off once on. Needs the
    /// <c>s3:PutBucketObjectLockConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown if
    /// a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="objectLock">
    /// The <see cref="ObjectLockConfiguration"/>.
    /// </param>
    /// <param name="objectLockToken">
    /// Optional token for a bucket with replication.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="objectLock"/> is <c>null</c>.
    /// </exception>
    Task SetObjectLockAsync(string bucketName, ObjectLockConfiguration objectLock, string? objectLockToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAnalyticsConfigurationAsync"/> operation returns one storage class analysis configuration
    /// of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetAnalyticsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="AnalyticsConfiguration"/>, or <c>null</c> when there is none with that ID.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task<AnalyticsConfiguration?> GetAnalyticsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetAnalyticsConfigurationAsync"/> operation creates or replaces a storage class analysis
    /// configuration, by its ID.
    /// </summary>
    /// <remarks>
    /// A bucket has up to 1,000 of them. Needs the <c>s3:PutAnalyticsConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="configuration">
    /// The <see cref="AnalyticsConfiguration"/>, with its ID in <see cref="AnalyticsConfiguration.AnalyticsId"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="configuration"/> has no ID.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    Task SetAnalyticsConfigurationAsync(string bucketName, AnalyticsConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAnalyticsConfigurationAsync"/> operation deletes a storage class analysis
    /// configuration. One that does not exist is ignored.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutAnalyticsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task DeleteAnalyticsConfigurationAsync(string bucketName, string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAnalyticsConfigurationsAsync"/> operation lists the storage class analysis configurations
    /// of a bucket, a page at a time as you read them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetAnalyticsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="AnalyticsConfiguration"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<AnalyticsConfiguration> GetAnalyticsConfigurationsAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetInventoryConfigurationAsync"/> operation returns one S3 Inventory report configuration of
    /// a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetInventoryConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="InventoryConfiguration"/>, or <c>null</c> when there is none with that ID.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task<InventoryConfiguration?> GetInventoryConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetInventoryConfigurationAsync"/> operation creates or replaces a S3 Inventory report
    /// configuration, by its ID.
    /// </summary>
    /// <remarks>
    /// A bucket has up to 1,000 of them. Needs the <c>s3:PutInventoryConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="configuration">
    /// The <see cref="InventoryConfiguration"/>, with its ID in <see cref="InventoryConfiguration.InventoryId"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="configuration"/> has no ID.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    Task SetInventoryConfigurationAsync(string bucketName, InventoryConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteInventoryConfigurationAsync"/> operation deletes a S3 Inventory report configuration.
    /// One that does not exist is ignored.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutInventoryConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task DeleteInventoryConfigurationAsync(string bucketName, string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetInventoryConfigurationsAsync"/> operation lists the S3 Inventory report configurations of
    /// a bucket, a page at a time as you read them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetInventoryConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="InventoryConfiguration"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<InventoryConfiguration> GetInventoryConfigurationsAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetMetricsConfigurationAsync"/> operation returns one CloudWatch request metrics
    /// configuration of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetMetricsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="MetricsConfiguration"/>, or <c>null</c> when there is none with that ID.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task<MetricsConfiguration?> GetMetricsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetMetricsConfigurationAsync"/> operation creates or replaces a CloudWatch request metrics
    /// configuration, by its ID.
    /// </summary>
    /// <remarks>
    /// A bucket has up to 1,000 of them. Needs the <c>s3:PutMetricsConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="configuration">
    /// The <see cref="MetricsConfiguration"/>, with its ID in <see cref="MetricsConfiguration.MetricsId"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="configuration"/> has no ID.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    Task SetMetricsConfigurationAsync(string bucketName, MetricsConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteMetricsConfigurationAsync"/> operation deletes a CloudWatch request metrics
    /// configuration. One that does not exist is ignored.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutMetricsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task DeleteMetricsConfigurationAsync(string bucketName, string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetMetricsConfigurationsAsync"/> operation lists the CloudWatch request metrics
    /// configurations of a bucket, a page at a time as you read them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetMetricsConfiguration</c> permission. A <see cref="AwsServiceException"/> will be thrown
    /// if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="MetricsConfiguration"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<MetricsConfiguration> GetMetricsConfigurationsAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetIntelligentTieringConfigurationAsync"/> operation returns one S3 Intelligent-Tiering
    /// archive configuration of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetIntelligentTieringConfiguration</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IntelligentTieringConfiguration"/>, or <c>null</c> when there is none with that ID.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task<IntelligentTieringConfiguration?> GetIntelligentTieringConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetIntelligentTieringConfigurationAsync"/> operation creates or replaces a S3
    /// Intelligent-Tiering archive configuration, by its ID.
    /// </summary>
    /// <remarks>
    /// A bucket has up to 1,000 of them. Needs the <c>s3:PutIntelligentTieringConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="configuration">
    /// The <see cref="IntelligentTieringConfiguration"/>, with its ID in
    /// <see cref="IntelligentTieringConfiguration.IntelligentTieringId"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="configuration"/> has no ID.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    Task SetIntelligentTieringConfigurationAsync(string bucketName, IntelligentTieringConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteIntelligentTieringConfigurationAsync"/> operation deletes a S3 Intelligent-Tiering
    /// archive configuration. One that does not exist is ignored.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:PutIntelligentTieringConfiguration</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="id">
    /// The ID of the configuration.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> or <paramref name="id"/> is not valid.
    /// </exception>
    Task DeleteIntelligentTieringConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetIntelligentTieringConfigurationsAsync"/> operation lists the S3 Intelligent-Tiering
    /// archive configurations of a bucket, a page at a time as you read them.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetIntelligentTieringConfiguration</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of <see cref="IntelligentTieringConfiguration"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    IAsyncEnumerable<IntelligentTieringConfiguration> GetIntelligentTieringConfigurationsAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CreateMetadataConfigurationAsync"/> operation turns on S3 Metadata, which keeps queryable
    /// Apache Iceberg tables of the bucket's objects in an AWS managed table bucket.
    /// </summary>
    /// <remarks>
    /// The journal table records every change; the inventory table, if turned on, lists every object. The tables
    /// start as <c>CREATING</c>; read <see cref="GetMetadataConfigurationAsync"/> until they are <c>ACTIVE</c>
    /// before updating them. Needs the <c>s3:CreateBucketMetadataTableConfiguration</c> permission and the
    /// <c>s3tables:CreateTableBucket</c>, <c>s3tables:CreateNamespace</c>, <c>s3tables:CreateTable</c>,
    /// <c>s3tables:GetTable</c>, <c>s3tables:PutTablePolicy</c>, <c>s3tables:PutTableEncryption</c> and
    /// <c>kms:DescribeKey</c> permissions. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="configuration">
    /// The <see cref="MetadataConfiguration"/>, with the journal table and, optionally, the inventory table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid, or <paramref name="configuration"/> has no journal table.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    Task CreateMetadataConfigurationAsync(string bucketName, MetadataConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetMetadataConfigurationAsync"/> operation returns the S3 Metadata settings and table status
    /// of a bucket.
    /// </summary>
    /// <remarks>
    /// Needs the <c>s3:GetBucketMetadataTableConfiguration</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="MetadataConfigurationResult"/> with the settings and the status of each table, or <c>null</c>
    /// when S3 Metadata is off.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task<MetadataConfigurationResult?> GetMetadataConfigurationAsync(string bucketName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteMetadataConfigurationAsync"/> operation turns off S3 Metadata. A bucket without it is
    /// ignored.
    /// </summary>
    /// <remarks>
    /// The tables are kept. Needs the <c>s3:DeleteBucketMetadataTableConfiguration</c> permission. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    Task DeleteMetadataConfigurationAsync(string bucketName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateMetadataInventoryTableAsync"/> operation turns the S3 Metadata inventory table on or
    /// off, or changes its encryption.
    /// </summary>
    /// <remarks>
    /// The journal table must be <c>ACTIVE</c>. Needs the <c>s3:UpdateBucketMetadataInventoryTableConfiguration</c>
    /// permission, and the S3 Tables permissions of <see cref="CreateMetadataConfigurationAsync"/> when the table
    /// is turned on. A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="inventoryTable">
    /// The <see cref="InventoryTableConfigurationUpdates"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="inventoryTable"/> is <c>null</c>.
    /// </exception>
    Task UpdateMetadataInventoryTableAsync(string bucketName, InventoryTableConfigurationUpdates inventoryTable,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateMetadataJournalTableAsync"/> operation changes how long the S3 Metadata journal table
    /// keeps records.
    /// </summary>
    /// <remarks>
    /// The journal table must be <c>ACTIVE</c>; AWS returns 400 <c>InvalidRequest</c> otherwise. Needs the
    /// <c>s3:UpdateBucketMetadataJournalTableConfiguration</c> permission. A <see cref="AwsServiceException"/> will
    /// be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="journalTable">
    /// The <see cref="JournalTableConfigurationUpdates"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="journalTable"/> is <c>null</c>.
    /// </exception>
    Task UpdateMetadataJournalTableAsync(string bucketName, JournalTableConfigurationUpdates journalTable,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateMetadataAnnotationTableAsync"/> operation turns the S3 Metadata annotation table on or
    /// off, which records object annotations.
    /// </summary>
    /// <remarks>
    /// The journal table must be <c>ACTIVE</c>. Needs the
    /// <c>s3:UpdateBucketMetadataAnnotationTableConfiguration</c> and <c>iam:PassRole</c> permissions. A
    /// <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bucketName">
    /// The name of the bucket.
    /// </param>
    /// <param name="annotationTable">
    /// The <see cref="AnnotationTableConfigurationUpdates"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="bucketName"/> is not valid.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="annotationTable"/> is <c>null</c>.
    /// </exception>
    Task UpdateMetadataAnnotationTableAsync(string bucketName, AnnotationTableConfigurationUpdates annotationTable,
        CancellationToken cancellationToken = default);
}
