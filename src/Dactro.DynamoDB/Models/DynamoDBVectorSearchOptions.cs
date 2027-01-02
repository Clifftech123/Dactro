namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.SearchVectorsAsync"/>.
/// </summary>
public sealed class DynamoDBVectorSearchOptions
{
    /// <summary>
    /// Gets or sets a condition the items must meet to be returned.
    /// </summary>
    public string? SearchConditionExpression { get; set; }

    /// <summary>
    /// Gets or sets the attributes to return, separated by commas. By default every attribute is returned.
    /// </summary>
    public string? ProjectionExpression { get; set; }

    /// <summary>
    /// Gets or sets placeholders for attribute names in the expressions.
    /// </summary>
    public Dictionary<string, string>? ExpressionAttributeNames { get; set; }

    /// <summary>
    /// Gets or sets the values the expressions use.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExpressionAttributeValues { get; set; }
}
