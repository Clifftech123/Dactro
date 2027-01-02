namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.QueryAsync"/> and <see cref="IDynamoDBItemClient.QueryPageAsync"/>.
/// </summary>
public sealed class DynamoDBQueryOptions
{
    /// <summary>
    /// Gets or sets the secondary index to query. By default the table is queried.
    /// </summary>
    public string? IndexName { get; set; }

    /// <summary>
    /// Gets or sets a condition on attributes other than the key. It is applied after the items are read, so items
    /// it leaves out still count against <see cref="Limit"/> and the read capacity.
    /// </summary>
    public string? FilterExpression { get; set; }

    /// <summary>
    /// Gets or sets the attributes to return, separated by commas. By default every attribute is returned.
    /// </summary>
    public string? ProjectionExpression { get; set; }

    /// <summary>
    /// Gets or sets placeholders for attribute names in the expressions, such as <c>#status</c> for
    /// <c>status</c>.
    /// </summary>
    public Dictionary<string, string>? ExpressionAttributeNames { get; set; }

    /// <summary>
    /// Gets or sets the values the expressions use, such as <c>:customer</c>.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExpressionAttributeValues { get; set; }

    /// <summary>
    /// Gets or sets whether items come in ascending order of sort key. Defaults to <c>true</c>; set it to
    /// <c>false</c> for the newest or largest first.
    /// </summary>
    public bool ScanIndexForward { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the query returns every write that succeeded before it. A global secondary index does
    /// not support it, and AWS returns a <c>ValidationException</c>.
    /// </summary>
    public bool ConsistentRead { get; set; }

    /// <summary>
    /// Gets or sets the most items DynamoDB reads for one page, at least 1. A page also stops at 1 MB. By default a
    /// page holds as many items as fit in 1 MB.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// Gets or sets where to continue: the <see cref="DynamoDBItemPage.LastEvaluatedKey"/> of the page before.
    /// By default the query starts at the beginning.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExclusiveStartKey { get; set; }

    /// <summary>
    /// Gets or sets which attributes to return: <see cref="Select.ALL_ATTRIBUTES"/> (the default),
    /// <see cref="Select.ALL_PROJECTED_ATTRIBUTES"/> for an index, <see cref="Select.SPECIFIC_ATTRIBUTES"/> with
    /// <see cref="ProjectionExpression"/>, or <see cref="Select.COUNT"/> to return no items and only the page's
    /// <see cref="DynamoDBItemPage.Count"/>. With <see cref="Select.COUNT"/>, use the page method and add up the
    /// counts: the streaming method has no items to return.
    /// </summary>
    public Select? Select { get; set; }
}
