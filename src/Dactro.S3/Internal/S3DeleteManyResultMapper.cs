namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="DeleteObjectsResponse"/> batches into one <see cref="S3DeleteManyResult"/>.
/// </summary>
internal static class S3DeleteManyResultMapper
{
    internal static S3DeleteManyResult ToS3DeleteManyResult(IEnumerable<DeleteObjectsResponse> responses)
    {
        var deleted = new List<string>();
        var failed = new List<S3DeleteFailure>();
        foreach (var response in responses)
        {
            deleted.AddRange(response.DeletedObjects?.Select(item => item.Key) ?? []);
            failed.AddRange(response.DeleteErrors?.Select(error =>
                new S3DeleteFailure(error.Key, error.Code, error.Message)) ?? []);
        }

        return new S3DeleteManyResult(deleted, failed);
    }
}
