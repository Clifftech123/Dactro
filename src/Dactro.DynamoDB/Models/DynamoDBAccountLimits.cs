namespace Dactro.DynamoDB;

/// <summary>
/// The provisioned capacity limits of the account in the client's Region, from
/// <see cref="IDynamoDBTableClient.GetLimitsAsync"/>.
/// </summary>
/// <param name="AccountMaxReadCapacityUnits">
/// The most read capacity units all tables and indexes of the account can have together.
/// </param>
/// <param name="AccountMaxWriteCapacityUnits">
/// The most write capacity units all tables and indexes of the account can have together.
/// </param>
/// <param name="TableMaxReadCapacityUnits">
/// The most read capacity units one table or index can have.
/// </param>
/// <param name="TableMaxWriteCapacityUnits">
/// The most write capacity units one table or index can have.
/// </param>
public sealed record DynamoDBAccountLimits(long? AccountMaxReadCapacityUnits, long? AccountMaxWriteCapacityUnits,
    long? TableMaxReadCapacityUnits, long? TableMaxWriteCapacityUnits);
