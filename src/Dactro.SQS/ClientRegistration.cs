using Amazon.SQS;

namespace Dactro;

/// <summary>Registers the Amazon SQS client.</summary>
public static class SQSClientRegistration
{
    /// <summary>
    /// Registers the Amazon SQS client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddSQS(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSQS>(_ => new AmazonSQSClient());
}
