using Amazon.EventBridge;

namespace Dactro;

/// <summary>Registers the Amazon EventBridge client.</summary>
public static class EventBridgeClientRegistration
{
    /// <summary>
    /// Registers the Amazon EventBridge client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddEventBridge(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonEventBridge>(_ => new AmazonEventBridgeClient());
}
