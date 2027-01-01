using System.Text;

namespace Dactro.S3.Internal;

/// <summary>
/// Checks arguments against the limits in the Amazon S3 documentation before a request is sent.
/// </summary>
internal static class S3ArgumentGuard
{
    // Object keys are limited to 1,024 bytes of UTF-8 (Amazon S3 User Guide, "Naming Amazon S3 objects").
    internal const int MaxKeyBytes = 1024;

    // One PutObject or CopyObject request handles up to 5 GB (Amazon S3 User Guide, "Uploading objects").
    internal const long MaxSingleRequestBytes = 5L * 1024 * 1024 * 1024;

    // An object has at most 10,000 parts of up to 5 GiB (Amazon S3 User Guide, "Amazon S3 multipart upload limits").
    internal const int MaxParts = 10_000;
    internal const long MaxObjectBytes = MaxParts * S3TransferOptions.MaximumPartSize;

    // DeleteObjects takes up to 1,000 keys a request (Amazon S3 API Reference, "DeleteObjects").
    internal const int MaxKeysPerDelete = 1000;

    // Up to 10 tags, keys up to 128 characters, values up to 256 (Amazon S3 User Guide, "Categorizing your
    // objects using tags").
    internal const int MaxTags = 10;
    internal const int MaxBucketTags = 50;
    internal const int MaxBucketPolicyBytes = 20 * 1024;
    internal const int MaxTagKeyLength = 128;
    internal const int MaxTagValueLength = 256;

    // Presigned URLs signed with Signature Version 4 last up to 7 days (Amazon S3 User Guide, "Using presigned URLs").
    internal static readonly TimeSpan MaxExpiresIn = TimeSpan.FromDays(7);

    internal static void BucketName(string bucketName, string? parameterName = null) =>
        ArgumentException.ThrowIfNullOrWhiteSpace(bucketName, parameterName ?? nameof(bucketName));

    internal static void Key(string key, string? parameterName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, parameterName ?? nameof(key));
        if (Encoding.UTF8.GetByteCount(key) > MaxKeyBytes)
            throw new ArgumentException($"An object key can be at most {MaxKeyBytes} bytes in UTF-8.",
                parameterName ?? nameof(key));
    }

    internal static void Content(Stream content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanRead)
            throw new ArgumentException("The content stream must be readable.", nameof(content));
        if (content.CanSeek && content.Length - content.Position > MaxObjectBytes)
            throw new ArgumentException("An object can be at most 10,000 parts of 5 GiB.", nameof(content));
    }

    internal static void Part(Stream content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanRead)
            throw new ArgumentException("The content stream must be readable.", nameof(content));
        // Each part is sent with its Content-Length, so its length must be known before it is sent.
        if (!content.CanSeek)
            throw new ArgumentException(
                "A part must support seeking, so its length is known. UploadAsync takes streams of unknown length.",
                nameof(content));
        if (content.Length - content.Position > S3TransferOptions.MaximumPartSize)
            throw new ArgumentException("A part can be at most 5 GiB.", nameof(content));
    }

    internal static void UploadedParts(IReadOnlyCollection<S3UploadedPart> parts)
    {
        if (parts.Count is 0 or > MaxParts)
            throw new ArgumentException("An upload is completed with 1 to 10,000 parts.", nameof(parts));
        var numbers = new HashSet<int>();
        foreach (var part in parts)
        {
            ArgumentNullException.ThrowIfNull(part, nameof(parts));
            PartNumber(part.PartNumber, nameof(parts));
            ArgumentException.ThrowIfNullOrWhiteSpace(part.ETag, nameof(parts));
            if (!numbers.Add(part.PartNumber))
                throw new ArgumentException($"Part {part.PartNumber} is listed more than once.", nameof(parts));
        }
    }

    internal static void Transfer(S3TransferOptions transfer, string parameterName)
    {
        if (transfer.MultipartThreshold is < 0 or > MaxSingleRequestBytes)
            throw new ArgumentException("The multipart threshold must be from 0 to 5 GiB, the most one request sends.",
                parameterName);
        PartSize(transfer.PartSize, parameterName);
        if (transfer.MaximumConcurrency < 1)
            throw new ArgumentException("At least one part must be able to move at a time.", parameterName);
    }

    internal static void PartSize(long partSize, string parameterName)
    {
        if (partSize is < S3TransferOptions.MinimumPartSize or > S3TransferOptions.MaximumPartSize)
            throw new ArgumentException("A part must be from 5 MiB to 5 GiB.", parameterName);
    }

    internal static void PartNumber(int partNumber, string? parameterName = null)
    {
        if (partNumber is < 1 or > MaxParts)
            throw new ArgumentOutOfRangeException(parameterName ?? nameof(partNumber), partNumber,
                "A part number is from 1 to 10,000.");
    }

    internal static void MultipartUpload(S3MultipartUpload upload)
    {
        ArgumentNullException.ThrowIfNull(upload);
        BucketName(upload.BucketName, nameof(upload));
        Key(upload.Key, nameof(upload));
        ArgumentException.ThrowIfNullOrWhiteSpace(upload.UploadId, nameof(upload));
    }

    // Annotation names are 1 to 512 letters, digits, "_", "." and "-", never starting with "aws" or "s3", and payloads
    // are 1 byte to 1 MiB (Amazon S3 User Guide, "Annotating your objects").
    internal const int MaxAnnotationNameLength = 512;
    internal const int MaxAnnotationBytes = 1024 * 1024;

    internal static void AnnotationName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > MaxAnnotationNameLength
            || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '-'))
            throw new ArgumentException(
                $"An annotation name has 1 to {MaxAnnotationNameLength} letters, digits, underscores, periods and " +
                "hyphens.", nameof(name));
        if (name.StartsWith("aws", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("s3", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("An annotation name cannot start with \"aws\" or \"s3\".", nameof(name));
    }

    internal static void AnnotationContent(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length is 0 or > MaxAnnotationBytes)
            throw new ArgumentException("An annotation has 1 byte to 1 MiB.", nameof(content));
    }

    internal static void Tags(IDictionary<string, string> tags, string parameterName, int maxTags = MaxTags)
    {
        if (tags.Count > maxTags)
            throw new ArgumentException(
                $"{(maxTags == MaxTags ? "An object" : "A bucket")} can have at most {maxTags} tags.", parameterName);
        foreach (var (key, value) in tags)
        {
            if (string.IsNullOrEmpty(key) || CountCharacters(key) > MaxTagKeyLength)
                throw new ArgumentException($"A tag key must have 1 to {MaxTagKeyLength} characters.", parameterName);
            if (CountCharacters(value ?? "") > MaxTagValueLength)
                throw new ArgumentException($"A tag value can have at most {MaxTagValueLength} characters.",
                    parameterName);
        }
    }

    internal static void Conditions(bool overwrite, string? ifMatch, string parameterName)
    {
        if (!overwrite && ifMatch is not null)
            throw new ArgumentException(
                "Overwrite = false asks for a new object and IfMatch for an existing one. Set only one.", parameterName);
    }

    internal static void Range(S3ByteRange range, string parameterName)
    {
        if (range.Start < 0 || range.End < range.Start)
            throw new ArgumentException("A range starts at 0 or more and ends at or after its start.", parameterName);
    }

    internal static void ExpiresIn(TimeSpan expiresIn)
    {
        if (expiresIn < TimeSpan.FromSeconds(1) || expiresIn > MaxExpiresIn)
            throw new ArgumentOutOfRangeException(nameof(expiresIn), expiresIn,
                "A presigned URL can last from one second to seven days.");
    }

    // AWS counts tag lengths in Unicode characters, so a character outside the BMP counts once, not twice.
    private static int CountCharacters(string value) => value.EnumerateRunes().Count();

    // General purpose bucket names (Amazon S3 User Guide, "General purpose bucket naming rules"). Only creation is
    // checked: older buckets in us-east-1 may have names these rules no longer allow.
    private static readonly string[] s_reservedBucketPrefixes = ["xn--", "sthree-", "amzn-s3-demo-"];
    private static readonly string[] s_reservedBucketSuffixes =
        ["-s3alias", "--ol-s3", ".mrap", "--x-s3", "--table-s3"];

    internal static void NewBucketName(string bucketName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucketName);
        if (bucketName.Length is < 3 or > 63
            || !bucketName.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '-')
            || !char.IsAsciiLetterOrDigit(bucketName[0]) || !char.IsAsciiLetterOrDigit(bucketName[^1])
            || bucketName.Contains("..", StringComparison.Ordinal)
            || System.Net.IPAddress.TryParse(bucketName, out _) && bucketName.Count(c => c == '.') == 3)
            throw new ArgumentException(
                "A bucket name has 3 to 63 lowercase letters, digits, periods and hyphens, starts and ends with a " +
                "letter or digit, has no two periods in a row and is not an IP address.", nameof(bucketName));
        if (s_reservedBucketPrefixes.Any(prefix => bucketName.StartsWith(prefix, StringComparison.Ordinal))
            || s_reservedBucketSuffixes.Any(suffix => bucketName.EndsWith(suffix, StringComparison.Ordinal)))
            throw new ArgumentException("The bucket name starts or ends with text that Amazon S3 reserves.",
                nameof(bucketName));
    }

    // Directory bucket names are base-name--zone-id--x-s3, with no periods (Amazon S3 User Guide, "Directory bucket
    // naming rules"). The zone is the part between the last two "--".
    internal static string DirectoryBucketZoneId(string bucketName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucketName);
        const string suffix = "--x-s3";
        var separator = bucketName.EndsWith(suffix, StringComparison.Ordinal)
            ? bucketName.LastIndexOf("--", bucketName.Length - suffix.Length - 1, StringComparison.Ordinal)
            : -1;
        if (bucketName.Length is < 3 or > 63 || separator < 1
            || !bucketName.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')
            || !char.IsAsciiLetterOrDigit(bucketName[0]))
            throw new ArgumentException(
                "A directory bucket name is base-name--zone-id--x-s3, such as logs--use1-az4--x-s3, with 3 to 63 " +
                "lowercase letters, digits and hyphens.", nameof(bucketName));
        return bucketName[(separator + 2)..^suffix.Length];
    }

    internal static void BucketPolicy(string policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);
        if (Encoding.UTF8.GetByteCount(policy) > MaxBucketPolicyBytes)
            throw new ArgumentException($"A bucket policy can be at most {MaxBucketPolicyBytes / 1024} KB.",
                nameof(policy));
    }

    internal static void ConfigurationId(string? id, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("The configuration needs an ID.", parameterName);
    }
}
