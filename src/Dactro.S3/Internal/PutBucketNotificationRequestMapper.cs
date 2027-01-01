namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="PutBucketNotificationRequest"/> from <see cref="S3BucketNotifications"/>.
/// </summary>
internal static class PutBucketNotificationRequestMapper
{
    // S3 replaces every destination with the ones sent, so an empty request removes them all.
    internal static PutBucketNotificationRequest ToPutBucketNotificationRequest(string bucketName,
        S3BucketNotifications notifications, bool skipDestinationValidation) =>
        new()
        {
            BucketName = bucketName,
            TopicConfigurations = [.. notifications.Topics],
            QueueConfigurations = [.. notifications.Queues],
            LambdaFunctionConfigurations = [.. notifications.LambdaFunctions],
            EventBridgeConfiguration = notifications.EventBridgeEnabled ? new EventBridgeConfiguration() : null,
            SkipDestinationValidation = skipDestinationValidation ? true : null,
        };
}
