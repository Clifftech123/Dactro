namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="PutBucketRequest"/> for a general purpose or a directory bucket.
/// </summary>
internal static class PutBucketRequestMapper
{
    // The SDK sets the Region the client uses as the bucket's location, so a new bucket is created in that Region.
    internal static PutBucketRequest ToPutBucketRequest(string bucketName, S3CreateBucketOptions options) =>
        new()
        {
            BucketName = bucketName,
            ObjectLockEnabledForBucket = options.ObjectLockEnabled ? true : null,
            ObjectOwnership = options.ObjectOwnership,
            BucketNamespace = options.Namespace,
            PutBucketConfiguration = options.Tags.Count == 0
                ? null
                : new PutBucketConfiguration { Tags = options.Tags.ToTagSet() },
        };

    internal static PutBucketRequest ToDirectoryBucketRequest(string bucketName, string zoneId,
        LocationType locationType) =>
        new()
        {
            BucketName = bucketName,
            PutBucketConfiguration = new PutBucketConfiguration
            {
                BucketInfo = new BucketInfo
                {
                    Type = BucketType.Directory,
                    DataRedundancy = locationType == LocationType.LocalZone
                        ? DataRedundancy.SingleLocalZone
                        : DataRedundancy.SingleAvailabilityZone,
                },
                Location = new LocationInfo { Type = locationType, Name = zoneId },
            },
        };
}
