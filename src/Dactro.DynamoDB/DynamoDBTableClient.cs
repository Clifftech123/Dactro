namespace Dactro.DynamoDB;

/// <summary>
/// The <see cref="IDynamoDBTableClient"/> that manages Amazon DynamoDB tables through the AWS SDK.
/// </summary>
public sealed partial class DynamoDBTableClient : IDynamoDBTableClient
{
    private readonly IAmazonDynamoDB _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamoDBTableClient"/> class.
    /// </summary>
    /// <param name="client">
    /// The <see cref="IAmazonDynamoDB"/> client that sends the requests.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> is <c>null</c>.
    /// </exception>
    public DynamoDBTableClient(IAmazonDynamoDB client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }
}
