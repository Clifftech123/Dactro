using Amazon.DynamoDBv2;

namespace Dactro;

public static class DynamoDBClientRegistration
{
    /// <summary>Register the native DynamoDB client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddDynamoDB(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonDynamoDB>(_ => new AmazonDynamoDBClient());
}
