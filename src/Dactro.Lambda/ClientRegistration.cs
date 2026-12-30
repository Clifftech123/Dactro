using Amazon.Lambda;

namespace Dactro;

/// <summary>Registers the AWS Lambda client.</summary>
public static class LambdaClientRegistration
{
    /// <summary>
    /// Registers the AWS Lambda client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddLambda(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonLambda>(_ => new AmazonLambdaClient());
}
