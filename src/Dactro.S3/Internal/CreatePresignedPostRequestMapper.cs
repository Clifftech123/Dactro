namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="CreatePresignedPostRequest"/> for a browser form upload.
/// </summary>
internal static class CreatePresignedPostRequestMapper
{
    internal static CreatePresignedPostRequest ToCreatePresignedPostRequest(string bucketName, string key,
        TimeSpan expiresIn, S3PresignedPostOptions? options)
    {
        var request = new CreatePresignedPostRequest
        {
            BucketName = bucketName,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiresIn),
            Fields = [],
            Conditions = [],
        };
        if (options is null)
            return request;

        // Every field is also an exact-match condition of the signed policy, so the browser cannot change it.
        if (options.ContentType is { } contentType)
            AddExactField(request, "Content-Type", contentType);
        foreach (var (name, value) in options.Metadata)
            AddExactField(request, $"x-amz-meta-{name}", value);
        if (options.MinimumSize is not null || options.MaximumSize is not null)
            request.Conditions.Add(S3PostCondition.ContentLengthRange(options.MinimumSize ?? 0,
                options.MaximumSize ?? S3TransferOptions.MaximumPartSize));
        return request;
    }

    private static void AddExactField(CreatePresignedPostRequest request, string name, string value)
    {
        request.Fields[name] = value;
        request.Conditions.Add(S3PostCondition.ExactMatch(name, value));
    }
}
