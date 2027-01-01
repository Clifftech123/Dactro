namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="CompleteMultipartUploadRequest"/> that joins the parts into the object.
/// </summary>
internal static class CompleteMultipartUploadRequestMapper
{
    internal static CompleteMultipartUploadRequest ToCompleteMultipartUploadRequest(S3MultipartUpload upload,
        IEnumerable<S3UploadedPart> parts, S3CompleteMultipartUploadOptions? options) =>
        new()
        {
            BucketName = upload.BucketName,
            Key = upload.Key,
            UploadId = upload.UploadId,
            // AWS needs the parts in ascending order of part number.
            PartETags = parts.OrderBy(part => part.PartNumber).Select(ToPartETag).ToList(),
            IfMatch = options?.IfMatch,
            // If-None-Match: * makes AWS refuse to complete the upload over an existing key.
            IfNoneMatch = options?.Overwrite == false ? "*" : null,
        };

    private static PartETag ToPartETag(S3UploadedPart part)
    {
        var tag = new PartETag { PartNumber = part.PartNumber, ETag = part.ETag };
        foreach (var (algorithm, value) in part.Checksums)
        {
            switch (algorithm)
            {
                case "CRC32": tag.ChecksumCRC32 = value; break;
                case "CRC32C": tag.ChecksumCRC32C = value; break;
                case "CRC64NVME": tag.ChecksumCRC64NVME = value; break;
                case "SHA1": tag.ChecksumSHA1 = value; break;
                case "SHA256": tag.ChecksumSHA256 = value; break;
                case "SHA512": tag.ChecksumSHA512 = value; break;
                case "MD5": tag.ChecksumMD5 = value; break;
                case "XXHASH64": tag.ChecksumXXHASH64 = value; break;
                case "XXHASH3": tag.ChecksumXXHASH3 = value; break;
                case "XXHASH128": tag.ChecksumXXHASH128 = value; break;
            }
        }
        return tag;
    }
}
