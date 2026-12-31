namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="GetObjectAttributesResponse"/> into <see cref="S3ObjectAttributes"/>.
/// </summary>
internal static class S3ObjectAttributesMapper
{
    internal static S3ObjectAttributes ToS3ObjectAttributes(GetObjectAttributesResponse response)
    {
        var checksums = new Dictionary<string, string>();
        if (response.Checksum is { } checksum)
        {
            Add(checksums, "CRC32", checksum.ChecksumCRC32);
            Add(checksums, "CRC32C", checksum.ChecksumCRC32C);
            Add(checksums, "CRC64NVME", checksum.ChecksumCRC64NVME);
            Add(checksums, "SHA1", checksum.ChecksumSHA1);
            Add(checksums, "SHA256", checksum.ChecksumSHA256);
            Add(checksums, "SHA512", checksum.ChecksumSHA512);
            Add(checksums, "MD5", checksum.ChecksumMD5);
            Add(checksums, "XXHASH64", checksum.ChecksumXXHASH64);
            Add(checksums, "XXHASH3", checksum.ChecksumXXHASH3);
            Add(checksums, "XXHASH128", checksum.ChecksumXXHASH128);
        }

        return new S3ObjectAttributes
        {
            Size = response.ObjectSize,
            ETag = response.ETag,
            LastModified = response.LastModified.ToUtcDateTimeOffset(),
            VersionId = response.VersionId,
            StorageClass = response.StorageClass,
            Checksums = checksums,
            PartsCount = response.ObjectParts?.TotalPartsCount,
        };
    }

    private static void Add(Dictionary<string, string> checksums, string algorithm, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            checksums[algorithm] = value;
    }
}
