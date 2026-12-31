namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetPreSignedUrlRequest"/>.
/// </summary>
internal static class GetPreSignedUrlRequestMapper
{
    internal static GetPreSignedUrlRequest ToGetPreSignedUrlRequest(string bucketName, string key, TimeSpan expiresIn,
        HttpVerb verb) =>
        new() { BucketName = bucketName, Key = key, Verb = verb, Expires = DateTime.UtcNow.Add(expiresIn) };
}
