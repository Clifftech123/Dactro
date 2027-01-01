namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<S3BucketNotifications> GetNotificationsAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketNotificationAsync(new GetBucketNotificationRequest { BucketName = bucketName },
                cancellationToken), cancellationToken).ConfigureAwait(false);
        return S3BucketNotificationsMapper.ToS3BucketNotifications(response);
    }

    /// <inheritdoc />
    public Task SetNotificationsAsync(string bucketName, S3BucketNotifications notifications,
        bool skipDestinationValidation = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notifications);
        var request = PutBucketNotificationRequestMapper.ToPutBucketNotificationRequest(bucketName, notifications,
            skipDestinationValidation);
        return SendAsync(bucketName, () => _client.PutBucketNotificationAsync(request, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteNotificationsAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SetNotificationsAsync(bucketName, new S3BucketNotifications(), cancellationToken: cancellationToken);
}
