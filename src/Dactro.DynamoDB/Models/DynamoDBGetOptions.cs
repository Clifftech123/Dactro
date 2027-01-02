namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.GetAsync"/>.
/// </summary>
public sealed class DynamoDBGetOptions
{
    /// <summary>
    /// Gets or sets whether the read returns every write that succeeded before it. By default the read is eventually
    /// consistent, which costs half as much but may miss a write from the last second.
    /// </summary>
    public bool ConsistentRead { get; set; }

    /// <summary>
    /// Gets or sets the attributes to return, separated by commas, such as <c>#name, email</c>. By default every
    /// attribute is returned.
    /// </summary>
    public string? ProjectionExpression { get; set; }

    /// <summary>
    /// Gets or sets placeholders for attribute names in <see cref="ProjectionExpression"/>, such as <c>#name</c>
    /// for <c>name</c>.
    /// </summary>
    public Dictionary<string, string>? ExpressionAttributeNames { get; set; }
}
