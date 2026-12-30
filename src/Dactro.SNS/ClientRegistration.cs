using Amazon.SimpleNotificationService;

namespace Dactro;

/// <summary>Registers the Amazon SNS client.</summary>
public static class SNSClientRegistration
{
    /// <summary>
    /// Registers the Amazon SNS client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddSNS(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleNotificationService>(_ => new AmazonSimpleNotificationServiceClient());
}
