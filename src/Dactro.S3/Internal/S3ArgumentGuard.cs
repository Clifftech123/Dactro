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

    // DeleteObjects takes up to 1,000 keys a request (Amazon S3 API Reference, "DeleteObjects").
    internal const int MaxKeysPerDelete = 1000;

    // Up to 10 tags, keys up to 128 characters, values up to 256 (Amazon S3 User Guide, "Categorizing your
    // objects using tags").
    internal const int MaxTags = 10;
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
        // PutObject sends Content-Length first, so the length must be known before the upload starts.
        if (!content.CanSeek)
            throw new ArgumentException(
                "The content stream must support seeking, so its length is known. Use multipart upload for streams of unknown length.",
                nameof(content));
        if (content.Length - content.Position > MaxSingleRequestBytes)
            throw new ArgumentException("One upload can send at most 5 GB. Use multipart upload for larger objects.",
                nameof(content));
    }

    internal static void Tags(IDictionary<string, string> tags, string parameterName)
    {
        if (tags.Count > MaxTags)
            throw new ArgumentException($"An object can have at most {MaxTags} tags.", parameterName);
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
}
