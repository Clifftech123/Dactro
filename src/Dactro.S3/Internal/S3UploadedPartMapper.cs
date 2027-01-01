namespace Dactro.S3.Internal;

/// <summary>
/// Turns what the AWS SDK returns for an uploaded or copied part into an <see cref="S3UploadedPart"/>.
/// </summary>
internal static class S3UploadedPartMapper
{
    internal static S3UploadedPart ToS3UploadedPart(int partNumber, UploadPartResponse response) =>
        new(partNumber, response.ETag)
        {
            Checksums = S3ChecksumsMapper.ToChecksums(response.ChecksumCRC32, response.ChecksumCRC32C,
                response.ChecksumCRC64NVME, response.ChecksumSHA1, response.ChecksumSHA256, response.ChecksumSHA512,
                response.ChecksumMD5, response.ChecksumXXHASH64, response.ChecksumXXHASH3, response.ChecksumXXHASH128),
        };

    internal static S3UploadedPart ToS3UploadedPart(int partNumber, CopyPartResponse response) =>
        new(partNumber, response.ETag)
        {
            Checksums = S3ChecksumsMapper.ToChecksums(response.ChecksumCRC32, response.ChecksumCRC32C,
                response.ChecksumCRC64NVME, response.ChecksumSHA1, response.ChecksumSHA256, response.ChecksumSHA512,
                response.ChecksumMD5, response.ChecksumXXHASH64, response.ChecksumXXHASH3, response.ChecksumXXHASH128),
        };
}
