namespace Dactro.DynamoDB;

/// <summary>
/// The <see cref="IDynamoDBItemClient"/> that works with Amazon DynamoDB through the AWS SDK.
/// </summary>
public sealed partial class DynamoDBItemClient : IDynamoDBItemClient
{
    private readonly IAmazonDynamoDB _client;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamoDBItemClient"/> class.
    /// </summary>
    /// <param name="client">
    /// The <see cref="IAmazonDynamoDB"/> client that sends the requests.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> is <c>null</c>.
    /// </exception>
    public DynamoDBItemClient(IAmazonDynamoDB client) : this(client, TimeProvider.System)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamoDBItemClient"/> class with the clock that times the waits
    /// between batch retries.
    /// </summary>
    /// <param name="client">
    /// The <see cref="IAmazonDynamoDB"/> client that sends the requests.
    /// </param>
    /// <param name="timeProvider">
    /// The <see cref="TimeProvider"/> that times the waits before unprocessed batch items are sent again.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> or <paramref name="timeProvider"/> is <c>null</c>.
    /// </exception>
    public DynamoDBItemClient(IAmazonDynamoDB client, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _client = client;
        _timeProvider = timeProvider;
    }
}
