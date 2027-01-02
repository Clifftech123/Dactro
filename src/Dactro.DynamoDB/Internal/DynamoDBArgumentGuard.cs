namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Checks arguments against the rules in the Amazon DynamoDB documentation before a request is sent.
/// </summary>
internal static class DynamoDBArgumentGuard
{
    // BatchWriteItem takes up to 25 put or delete requests (Amazon DynamoDB API Reference, "BatchWriteItem").
    internal const int MaxRequestsPerBatchWrite = 25;

    // A table is named by its name or its ARN, so only a blank value is rejected here.
    internal static void TableName(string tableName) => ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

    // A primary key is the partition key, and the sort key when the table has one (Amazon DynamoDB Developer Guide,
    // "Core components of Amazon DynamoDB").
    internal static void Key(IDictionary<string, AttributeValue> key, string? parameterName = null)
    {
        ArgumentNullException.ThrowIfNull(key, parameterName ?? nameof(key));
        if (key.Count is < 1 or > 2)
            throw new ArgumentException(
                "A key has the partition key attribute, and the sort key attribute when the table has one.",
                parameterName ?? nameof(key));
        Attributes(key, parameterName ?? nameof(key));
    }

    internal static void Item(IDictionary<string, AttributeValue> item, string? parameterName = null)
    {
        ArgumentNullException.ThrowIfNull(item, parameterName ?? nameof(item));
        if (item.Count == 0)
            throw new ArgumentException("An item has at least the attributes of its primary key.",
                parameterName ?? nameof(item));
        Attributes(item, parameterName ?? nameof(item));
    }

    internal static void Expression(string expression, string parameterName) =>
        ArgumentException.ThrowIfNullOrWhiteSpace(expression, parameterName);

    // Limit is at least 1 (Amazon DynamoDB API Reference, "Query").
    internal static void Limit(int? limit, string parameterName)
    {
        if (limit is < 1)
            throw new ArgumentException("Limit must be at least 1.", parameterName);
    }

    private static void Attributes(IDictionary<string, AttributeValue> attributes, string parameterName)
    {
        foreach (var (name, value) in attributes)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("An attribute name cannot be empty.", parameterName);
            if (value is null)
                throw new ArgumentException($"The attribute \"{name}\" has no value.", parameterName);
        }
    }
}
