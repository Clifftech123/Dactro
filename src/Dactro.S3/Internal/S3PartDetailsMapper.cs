namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="PartDetail"/> into <see cref="S3PartDetails"/>.
/// </summary>
internal static class S3PartDetailsMapper
{
    internal static S3PartDetails ToS3PartDetails(PartDetail part) =>
        new(part.PartNumber ?? 0, part.ETag, part.Size ?? 0, part.LastModified.ToUtcDateTimeOffset())
        {
            Checksums = S3ChecksumsMapper.ToChecksums(part.ChecksumCRC32, part.ChecksumCRC32C, part.ChecksumCRC64NVME,
                part.ChecksumSHA1, part.ChecksumSHA256, part.ChecksumSHA512, part.ChecksumMD5, part.ChecksumXXHASH64,
                part.ChecksumXXHASH3, part.ChecksumXXHASH128),
        };
}
