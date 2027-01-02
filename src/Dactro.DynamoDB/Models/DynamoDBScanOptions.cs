namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.ScanAsync"/> and <see cref="IDynamoDBItemClient.ScanPageAsync"/>.
/// </summary>
public sealed class DynamoDBScanOptions
{
    /// <summary>
    /// Gets or sets the secondary index to scan. By default the table is scanned.
    /// </summary>
    public string? IndexName { get; set; }

    /// <summary>
    /// Gets or sets a condition the items must meet. It is applied after the items are read, so items it leaves out
    /// still count against <see cref="Limit"/> and the read capacity.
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
    /// Gets or sets the values the expressions use, such as <c>:shipped</c>.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExpressionAttributeValues { get; set; }

    /// <summary>
    /// Gets or sets whether the scan returns every write that succeeded before it. A global secondary index does not
    /// support it.
    /// </summary>
    public bool ConsistentRead { get; set; }

    /// <summary>
    /// Gets or sets the most items DynamoDB reads for one page, at least 1. A page also stops at 1 MB.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// Gets or sets where to continue: the <see cref="DynamoDBItemPage.LastEvaluatedKey"/> of the page before.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExclusiveStartKey { get; set; }

    /// <summary>
    /// Gets or sets the segment this scan reads in a parallel scan, from 0 to <see cref="TotalSegments"/> - 1. Set
    /// it together with <see cref="TotalSegments"/>, and give each worker its own segment.
    /// </summary>
    public int? Segment { get; set; }

    /// <summary>
    /// Gets or sets how many segments a parallel scan divides the table into, from 1 to 1,000,000.
    /// </summary>
    public int? TotalSegments { get; set; }

    /// <summary>
    /// Gets or sets which attributes to return: <see cref="Select.ALL_ATTRIBUTES"/> (the default),
    /// <see cref="Select.ALL_PROJECTED_ATTRIBUTES"/> for an index, <see cref="Select.SPECIFIC_ATTRIBUTES"/> with
    /// <see cref="ProjectionExpression"/>, or <see cref="Select.COUNT"/> to return no items and only the page's
    /// <see cref="DynamoDBItemPage.Count"/>. With <see cref="Select.COUNT"/>, use the page method and add up the
    /// counts: the streaming method has no items to return.
    /// </summary>
    public Select? Select { get; set; }
}
