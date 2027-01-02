namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Checks arguments against the rules in the Amazon DynamoDB documentation before a request is sent.
/// </summary>
internal static class DynamoDBArgumentGuard
{
    // BatchWriteItem takes up to 25 put or delete requests (Amazon DynamoDB API Reference, "BatchWriteItem").
    internal const int MaxRequestsPerBatchWrite = 25;

    // BatchGetItem takes up to 100 keys (Amazon DynamoDB API Reference, "BatchGetItem").
    internal const int MaxKeysPerBatchGet = 100;

    // BatchExecuteStatement takes up to 25 statements (Amazon DynamoDB API Reference, "BatchExecuteStatement").
    internal const int MaxStatementsPerBatch = 25;

    // TransactWriteItems, TransactGetItems and ExecuteTransaction take 1 to 100 actions (Amazon DynamoDB API
    // Reference).
    internal const int MaxTransactionActions = 100;

    // A PartiQL statement is 1 to 8,192 characters (Amazon DynamoDB API Reference, "ExecuteStatement").
    internal const int MaxStatementLength = 8192;

    // A client request token is 1 to 36 characters (Amazon DynamoDB API Reference, "TransactWriteItems").
    internal const int MaxClientRequestTokenLength = 36;

    // SearchVectors takes a vector of 1 to 4,096 elements and returns 1 to 100 items (Amazon DynamoDB API Reference,
    // "SearchVectors").
    internal const int MaxSearchVectorLength = 4096;
    internal const int MaxTopK = 100;

    // Scan segments: TotalSegments is 1 to 1,000,000 and Segment is below it (Amazon DynamoDB API Reference, "Scan").
    internal const int MaxTotalSegments = 1_000_000;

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

    internal static void Segments(int? segment, int? totalSegments, string parameterName)
    {
        if (segment is null && totalSegments is null)
            return;
        if (segment is null || totalSegments is null)
            throw new ArgumentException("Segment and TotalSegments are set together.", parameterName);
        if (totalSegments is < 1 or > MaxTotalSegments || segment < 0 || segment >= totalSegments)
            throw new ArgumentException(
                $"TotalSegments is from 1 to {MaxTotalSegments:N0}, and Segment from 0 to TotalSegments - 1.",
                parameterName);
    }

    internal static void Statement(string statement, string? parameterName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statement, parameterName ?? nameof(statement));
        if (statement.Length > MaxStatementLength)
            throw new ArgumentException($"A statement can be at most {MaxStatementLength:N0} characters.",
                parameterName ?? nameof(statement));
    }

    internal static void TransactionActions(int count, string parameterName)
    {
        if (count is < 1 or > MaxTransactionActions)
            throw new ArgumentException($"A transaction has 1 to {MaxTransactionActions} actions.", parameterName);
    }

    internal static void ClientRequestToken(string? token, string parameterName)
    {
        if (token is not null && (token.Length is < 1 or > MaxClientRequestTokenLength))
            throw new ArgumentException(
                $"A client request token has 1 to {MaxClientRequestTokenLength} characters.", parameterName);
    }

    // Table, index and backup names are 3 to 255 letters, digits, "_", "-" and "." (Amazon DynamoDB Developer Guide,
    // "Supported data types and naming rules"). Existing tables may be named by ARN, so this is checked only for names
    // that create something.
    internal const int MinNameLength = 3;
    internal const int MaxNameLength = 255;

    internal static void NewName(string? name, string parameterName)
    {
        if (name is null || name.Length is < MinNameLength or > MaxNameLength
            || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.'))
            throw new ArgumentException(
                $"A name has {MinNameLength} to {MaxNameLength} letters, digits, underscores, hyphens and periods.",
                parameterName);
    }

    // A missing field of a request the caller passed is an ArgumentException on the request, not an
    // ArgumentNullException, which would say the request itself was null.
    internal static void RequestField(string? value, string field, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"The request needs {field}.", parameterName);
    }

    internal static void ResourceArn(string resourceArn, string? parameterName = null) =>
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceArn, parameterName ?? nameof(resourceArn));

    // A resource has at most 50 tags; keys are 1 to 128 characters and values up to 256 (Amazon DynamoDB Developer
    // Guide, "Tagging for DynamoDB").
    internal const int MaxTags = 50;
    internal const int MaxTagKeyLength = 128;
    internal const int MaxTagValueLength = 256;

    internal static void Tags(IDictionary<string, string> tags, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(tags, parameterName);
        if (tags.Count is 0 or > MaxTags)
            throw new ArgumentException($"Give 1 to {MaxTags} tags.", parameterName);
        foreach (var (key, value) in tags)
        {
            if (string.IsNullOrEmpty(key) || key.Length > MaxTagKeyLength)
                throw new ArgumentException($"A tag key has 1 to {MaxTagKeyLength} characters.", parameterName);
            if ((value ?? "").Length > MaxTagValueLength)
                throw new ArgumentException($"A tag value has at most {MaxTagValueLength} characters.",
                    parameterName);
        }
    }

    // Point-in-time recovery keeps 1 to 35 days (Amazon DynamoDB API Reference, "PointInTimeRecoverySpecification").
    internal static void RecoveryPeriod(int? days, string parameterName)
    {
        if (days is < 1 or > 35)
            throw new ArgumentOutOfRangeException(parameterName, days, "A recovery period is 1 to 35 days.");
    }

    internal static void SearchVector(List<AttributeValue> vector, string parameterName)
    {
        if (vector.Count is 0 or > MaxSearchVectorLength || vector.Any(value => value is null))
            throw new ArgumentException($"A search vector has 1 to {MaxSearchVectorLength:N0} values.", parameterName);
    }

    internal static void TopK(int topK, string parameterName)
    {
        if (topK is < 1 or > MaxTopK)
            throw new ArgumentOutOfRangeException(parameterName, topK, $"TopK is from 1 to {MaxTopK}.");
    }
}
