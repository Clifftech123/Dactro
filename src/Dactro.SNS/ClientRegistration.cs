using Amazon.SimpleNotificationService;

namespace Dactro;

public static class SNSClientRegistration
{
    /// <summary>Register the native SNS client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddSNS(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleNotificationService>(_ => new AmazonSimpleNotificationServiceClient());
}
