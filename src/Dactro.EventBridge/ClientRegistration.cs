using Amazon.EventBridge;

namespace Dactro;

public static class EventBridgeClientRegistration
{
    /// <summary>Register the native EventBridge client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddEventBridge(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonEventBridge>(_ => new AmazonEventBridgeClient());
}
