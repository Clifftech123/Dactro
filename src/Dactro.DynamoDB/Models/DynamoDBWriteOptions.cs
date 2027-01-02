namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBItemClient.PutAsync"/>, <see cref="IDynamoDBItemClient.UpdateAsync"/> and
/// <see cref="IDynamoDBItemClient.DeleteAsync"/>: a condition the item must meet, and the names and values the
/// expressions use, and what to return.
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

    /// <summary>
    /// Gets or sets what the write returns. For <see cref="IDynamoDBItemClient.PutAsync"/> and
    /// <see cref="IDynamoDBItemClient.DeleteAsync"/>, <see cref="ReturnValue.ALL_OLD"/> returns the item as it was
    /// before; by default nothing is returned. For <see cref="IDynamoDBItemClient.UpdateAsync"/> the default is
    /// <see cref="ReturnValue.ALL_NEW"/>, the whole item after the update; <see cref="ReturnValue.UPDATED_NEW"/>,
    /// <see cref="ReturnValue.ALL_OLD"/>, <see cref="ReturnValue.UPDATED_OLD"/> and <see cref="ReturnValue.NONE"/> are
    /// also allowed. Returned values are free of read capacity.
    /// </summary>
    public ReturnValue? ReturnValues { get; set; }

    /// <summary>
    /// Gets or sets whether a write whose condition fails returns the item as it is. With
    /// <see cref="Amazon.DynamoDBv2.ReturnValuesOnConditionCheckFailure.ALL_OLD"/>, the item is in the <c>Item</c> of
    /// the <see cref="ConditionalCheckFailedException"/> kept as the <see cref="Exception.InnerException"/> of the
    /// <see cref="AwsServiceException"/>, so no second read is needed to see why.
    /// </summary>
    public ReturnValuesOnConditionCheckFailure? ReturnValuesOnConditionCheckFailure { get; set; }
}
