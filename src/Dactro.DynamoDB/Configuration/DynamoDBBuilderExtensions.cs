using Dactro.DynamoDB;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dactro;

/// <summary>
/// Adds Amazon DynamoDB to a <see cref="DactroBuilder"/>.
/// </summary>
public static class DynamoDBBuilderExtensions
{
    /// <summary>
    /// The <see cref="AddDynamoDB"/> operation registers <see cref="IDynamoDBItemClient"/>,
    /// <see cref="IDynamoDBTableClient"/> and the Amazon DynamoDB client <see cref="IAmazonDynamoDB"/> as singletons.
    /// Clients the application registered before are kept.
    /// </summary>
    /// <remarks>
    /// The Amazon DynamoDB client uses the Region, service URL and retry settings of <see cref="DactroOptions"/>.
    /// Credentials are found the way the AWS SDK finds them. <see cref="IAmazonDynamoDB"/> stays available for the
    /// AWS SDK's document and object persistence models, and for the few operations the two clients leave out.
    /// </remarks>
    /// <param name="builder">
    /// The <see cref="DactroBuilder"/> to add the clients to.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>, so more services can be added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddDynamoDB(this DactroBuilder builder)
    {
        builder.AddAwsClient<IAmazonDynamoDB, AmazonDynamoDBConfig>(config => new AmazonDynamoDBClient(config));
        builder.Services.TryAddSingleton<IDynamoDBItemClient, DynamoDBItemClient>();
        builder.Services.TryAddSingleton<IDynamoDBTableClient, DynamoDBTableClient>();
        return builder;
    }
}
