using Amazon.SimpleEmailV2;

namespace Dactro;

/// <summary>Registers the Amazon SES client.</summary>
public static class SESClientRegistration
{
    /// <summary>
    /// Registers the Amazon SES client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddSES(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleEmailServiceV2>(_ => new AmazonSimpleEmailServiceV2Client());
}
