namespace Dactro.S3.Internal;

/// <summary>
/// Turns the checksum values the AWS SDK returns into a dictionary keyed by algorithm name.
/// </summary>
internal static class S3ChecksumsMapper
{
    internal static IReadOnlyDictionary<string, string> ToChecksums(string? crc32, string? crc32C, string? crc64Nvme,
        string? sha1, string? sha256, string? sha512, string? md5, string? xxHash64, string? xxHash3,
        string? xxHash128)
    {
        var checksums = new Dictionary<string, string>();
        Add(checksums, "CRC32", crc32);
        Add(checksums, "CRC32C", crc32C);
        Add(checksums, "CRC64NVME", crc64Nvme);
        Add(checksums, "SHA1", sha1);
        Add(checksums, "SHA256", sha256);
        Add(checksums, "SHA512", sha512);
        Add(checksums, "MD5", md5);
        Add(checksums, "XXHASH64", xxHash64);
        Add(checksums, "XXHASH3", xxHash3);
        Add(checksums, "XXHASH128", xxHash128);
        return checksums;
    }

    private static void Add(Dictionary<string, string> checksums, string algorithm, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            checksums[algorithm] = value;
    }
}
