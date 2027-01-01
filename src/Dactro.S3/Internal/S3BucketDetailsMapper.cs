namespace Dactro.S3.Internal;

/// <summary>
/// Maps the AWS SDK's <see cref="S3Bucket"/> to an <see cref="S3BucketDetails"/>.
/// </summary>
internal static class S3BucketDetailsMapper
{
    internal static S3BucketDetails ToS3BucketDetails(S3Bucket bucket) =>
        new(bucket.BucketName, bucket.CreationDate.ToUtcDateTimeOffset(), bucket.BucketRegion, bucket.BucketArn);
}
