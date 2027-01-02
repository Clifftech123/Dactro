namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.PutAsync"/>, <see cref="IDynamoDBItemClient.UpdateAsync"/> and
/// <see cref="IDynamoDBItemClient.DeleteAsync"/>: a condition the item must meet, and the names and values the
/// expressions use.
/// </summary>
public sealed class DynamoDBWriteOptions
{
    /// <summary>
    /// Gets or sets a condition the item must meet for the write to happen, such as
    /// <c>attribute_not_exists(pk)</c> to write only a new item, or <c>#version = :expected</c> to write only the
    /// version you read. When it does not hold, nothing is written and AWS returns the error code
    /// <c>ConditionalCheckFailedException</c>. Put values in <see cref="ExpressionAttributeValues"/>; never join user
    /// input into the expression.
    /// </summary>
    public string? ConditionExpression { get; set; }

    /// <summary>
    /// Gets or sets placeholders for attribute names in the expressions, such as <c>#version</c> for
    /// <c>version</c>. Use one for a name that is a DynamoDB reserved word or has special characters.
    /// </summary>
    public Dictionary<string, string>? ExpressionAttributeNames { get; set; }

    /// <summary>
    /// Gets or sets the values the expressions use, such as <c>:expected</c>.
    /// </summary>
    public Dictionary<string, AttributeValue>? ExpressionAttributeValues { get; set; }
}
