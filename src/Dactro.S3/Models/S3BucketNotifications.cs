namespace Dactro.S3;

/// <summary>
/// Where a bucket sends event notifications, such as when an object is created or deleted.
/// </summary>
public sealed class S3BucketNotifications
{
    /// <summary>
    /// Gets the Amazon SNS topics that receive events.
    /// </summary>
    public IList<TopicConfiguration> Topics { get; init; } = [];

    /// <summary>
    /// Gets the Amazon SQS queues that receive events.
    /// </summary>
    public IList<QueueConfiguration> Queues { get; init; } = [];

    /// <summary>
    /// Gets the AWS Lambda functions that receive events.
    /// </summary>
    public IList<LambdaFunctionConfiguration> LambdaFunctions { get; init; } = [];

    /// <summary>
    /// Gets or sets whether every event also goes to Amazon EventBridge.
    /// </summary>
    public bool EventBridgeEnabled { get; set; }
}
