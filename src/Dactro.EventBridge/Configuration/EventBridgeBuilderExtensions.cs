using Amazon.EventBridge;

namespace Dactro;

/// <summary>
/// Adds the Amazon EventBridge client to a <see cref="DactroBuilder"/>.
/// </summary>
public static class EventBridgeBuilderExtensions
{
    /// <summary>
    /// The <see cref="AddEventBridge"/> operation registers the Amazon EventBridge client as a singleton that is
    /// created on first use. A client the application registered before is kept.
    /// </summary>
    /// <remarks>
    /// The client uses the Region, service URL and retry settings of <see cref="DactroOptions"/>. Credentials are found
    /// the way the AWS SDK finds them. The client can be used directly as <see cref="IAmazonEventBridge"/>.
    /// </remarks>
    /// <param name="builder">
    /// The <see cref="DactroBuilder"/> to add the client to.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>, so more services can be added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddEventBridge(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonEventBridge, AmazonEventBridgeConfig>(
            config => new AmazonEventBridgeClient(config));
}
