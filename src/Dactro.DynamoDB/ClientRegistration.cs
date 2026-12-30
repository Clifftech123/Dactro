using Amazon.DynamoDBv2;

namespace Dactro;

/// <summary>Registers the Amazon DynamoDB client.</summary>
public static class DynamoDBClientRegistration
{
    /// <summary>
    /// Registers the Amazon DynamoDB client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddDynamoDB(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonDynamoDB>(_ => new AmazonDynamoDBClient());
}
