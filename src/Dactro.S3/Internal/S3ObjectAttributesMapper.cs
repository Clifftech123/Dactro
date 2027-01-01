namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="GetObjectAttributesResponse"/> into <see cref="S3ObjectAttributes"/>.
/// </summary>
internal static class S3ObjectAttributesMapper
{
    internal static S3ObjectAttributes ToS3ObjectAttributes(GetObjectAttributesResponse response)
    {
        var checksum = response.Checksum;
        return new S3ObjectAttributes
        {
            Size = response.ObjectSize,
            // GetObjectAttributes leaves the quotes off the ETag that every other response has.
            ETag = response.ETag is { Length: > 0 } etag && etag[0] != '"' ? $"\"{etag}\"" : response.ETag,
            LastModified = response.LastModified.ToUtcDateTimeOffset(),
            VersionId = response.VersionId,
            StorageClass = response.StorageClass,
            Checksums = checksum is null
                ? new Dictionary<string, string>()
                : S3ChecksumsMapper.ToChecksums(checksum.ChecksumCRC32, checksum.ChecksumCRC32C,
                    checksum.ChecksumCRC64NVME, checksum.ChecksumSHA1, checksum.ChecksumSHA256, checksum.ChecksumSHA512,
                    checksum.ChecksumMD5, checksum.ChecksumXXHASH64, checksum.ChecksumXXHASH3,
                    checksum.ChecksumXXHASH128),
            PartsCount = response.ObjectParts?.TotalPartsCount,
        };
    }
}
