namespace Dactro.S3.Internal;

/// <summary>
/// Maps the AWS SDK's <see cref="GetBucketNotificationResponse"/> to <see cref="S3BucketNotifications"/>.
/// </summary>
internal static class S3BucketNotificationsMapper
{
    internal static S3BucketNotifications ToS3BucketNotifications(GetBucketNotificationResponse response) =>
        new()
        {
            Topics = response.TopicConfigurations ?? [],
            Queues = response.QueueConfigurations ?? [],
            LambdaFunctions = response.LambdaFunctionConfigurations ?? [],
            EventBridgeEnabled = response.EventBridgeConfiguration is not null,
        };
}
