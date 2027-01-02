namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.ExecuteStatementAsync"/>.
/// </summary>
public sealed class DynamoDBStatementOptions
{
    /// <summary>
    /// Gets or sets whether a <c>SELECT</c> returns every write that succeeded before it.
    /// </summary>
    public bool ConsistentRead { get; set; }

    /// <summary>
    /// Gets or sets the most items a <c>SELECT</c> reads for one page, at least 1. A page also stops at 1 MB.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// Gets or sets where to continue: the <see cref="DynamoDBStatementPage.NextToken"/> of the page before.
    /// </summary>
    public string? NextToken { get; set; }
}
