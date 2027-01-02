namespace Dactro.DynamoDB;

/// <summary>
/// Puts, gets, updates, deletes and queries items in Amazon DynamoDB tables, and writes many items in batches.
/// </summary>
/// <remarks>
/// Register it with <c>AddDynamoDB()</c>. The guide is at https://github.com/Clifftech123/Dactro/blob/main/docs/dynamodb.md.
/// Items, keys and values use the AWS SDK's <see cref="AttributeValue"/>, so every DynamoDB data type is supported
/// and the AWS documentation applies as written. When AWS returns an error, an <see cref="AwsServiceException"/>
/// will be thrown with the status code, error code and request ID.
/// </remarks>
public interface IDynamoDBItemClient
{
    /// <summary>
    /// The <see cref="PutAsync"/> operation writes an item. By default an item with the same primary key is
    /// replaced.
    /// </summary>
    /// <remarks>
    /// Set <see cref="DynamoDBWriteOptions.ConditionExpression"/> to write only when a condition holds, such as
    /// <c>attribute_not_exists(pk)</c> to keep an existing item. When it does not hold, nothing is written and the
    /// <see cref="AwsServiceException.ErrorCode"/> is <c>ConditionalCheckFailedException</c>. An item can be at most
    /// 400 KB. Needs the <c>dynamodb:PutItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="item">
    /// The item, with every attribute of the table's primary key.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBWriteOptions"/> with a condition the item must meet.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the item is written.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="item"/> is empty or has an attribute with no name
    /// or no value.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="item"/> is <c>null</c>.
    /// </exception>
    Task PutAsync(string tableName, IDictionary<string, AttributeValue> item, DynamoDBWriteOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAsync"/> operation reads the item with a primary key.
    /// </summary>
    /// <remarks>
    /// The read is eventually consistent unless <see cref="DynamoDBGetOptions.ConsistentRead"/> is set. Needs the
    /// <c>dynamodb:GetItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="key">
    /// The primary key: the partition key attribute, and the sort key attribute when the table has one.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBGetOptions"/> for a consistent read and the attributes to return.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Dictionary{TKey, TValue}"/> of the item's attributes, or <c>null</c> when no item has the key, as
    /// DynamoDB itself answers.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="key"/> does not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="key"/> is <c>null</c>.
    /// </exception>
    Task<Dictionary<string, AttributeValue>?> GetAsync(string tableName, IDictionary<string, AttributeValue> key,
        DynamoDBGetOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateAsync"/> operation changes attributes of an item with an update expression, such as
    /// <c>SET #count = #count + :one</c>, and returns the item as it is after the update.
    /// </summary>
    /// <remarks>
    /// Like DynamoDB's UpdateItem, it creates the item when no item has the key. To change only an existing item,
    /// set <see cref="DynamoDBWriteOptions.ConditionExpression"/> to <c>attribute_exists(pk)</c>, with the name of
    /// the partition key. When a condition does not hold, nothing changes and the
    /// <see cref="AwsServiceException.ErrorCode"/> is <c>ConditionalCheckFailedException</c>. Needs the
    /// <c>dynamodb:UpdateItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="key">
    /// The primary key: the partition key attribute, and the sort key attribute when the table has one.
    /// </param>
    /// <param name="updateExpression">
    /// What to change, with <c>SET</c>, <c>REMOVE</c>, <c>ADD</c> and <c>DELETE</c> clauses. Its values go in
    /// <see cref="DynamoDBWriteOptions.ExpressionAttributeValues"/>.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBWriteOptions"/> with a condition, and the names and values the expressions use.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Dictionary{TKey, TValue}"/> of every attribute of the item after the update.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="updateExpression"/> is blank, or <paramref name="key"/> does
    /// not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="key"/> or <paramref name="updateExpression"/> is <c>null</c>.
    /// </exception>
    Task<Dictionary<string, AttributeValue>> UpdateAsync(string tableName, IDictionary<string, AttributeValue> key,
        string updateExpression, DynamoDBWriteOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAsync"/> operation deletes the item with a primary key. Nothing happens when no item has
    /// the key.
    /// </summary>
    /// <remarks>
    /// Set <see cref="DynamoDBWriteOptions.ConditionExpression"/> to delete only when a condition holds. When it does
    /// not hold, the item is kept and the <see cref="AwsServiceException.ErrorCode"/> is
    /// <c>ConditionalCheckFailedException</c>. Needs the <c>dynamodb:DeleteItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="key">
    /// The primary key: the partition key attribute, and the sort key attribute when the table has one.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBWriteOptions"/> with a condition the item must meet.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the item is deleted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="key"/> does not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="key"/> is <c>null</c>.
    /// </exception>
    Task DeleteAsync(string tableName, IDictionary<string, AttributeValue> key, DynamoDBWriteOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="QueryAsync"/> operation streams every item whose key matches a key condition, such as
    /// <c>pk = :customer AND begins_with(sk, :prefix)</c>, reading one page at a time.
    /// </summary>
    /// <remarks>
    /// The next page is read only when the items of the one before have been enumerated. To stop and continue later,
    /// as a web API does between requests, use <see cref="QueryPageAsync"/>. Needs the <c>dynamodb:Query</c>
    /// permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="keyConditionExpression">
    /// The condition on the key: equality on the partition key, and optionally a condition on the sort key. Its
    /// values go in <see cref="DynamoDBQueryOptions.ExpressionAttributeValues"/>.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBQueryOptions"/> for an index, a filter, the order and the page size.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of items, in sort key order.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="keyConditionExpression"/> is blank, or
    /// <see cref="DynamoDBQueryOptions.Limit"/> is less than 1.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keyConditionExpression"/> is <c>null</c>.
    /// </exception>
    IAsyncEnumerable<Dictionary<string, AttributeValue>> QueryAsync(string tableName, string keyConditionExpression,
        DynamoDBQueryOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="QueryPageAsync"/> operation reads one page of the items whose key matches a key condition, and
    /// the key to continue from.
    /// </summary>
    /// <remarks>
    /// Pass the page's <see cref="DynamoDBQueryPage.LastEvaluatedKey"/> as
    /// <see cref="DynamoDBQueryOptions.ExclusiveStartKey"/> to read the next page; it is <c>null</c> after the last
    /// one. A page stops at <see cref="DynamoDBQueryOptions.Limit"/> items read or 1 MB. Needs the
    /// <c>dynamodb:Query</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="keyConditionExpression">
    /// The condition on the key: equality on the partition key, and optionally a condition on the sort key.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBQueryOptions"/> for where to continue, an index, a filter, the order and the page
    /// size.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBQueryPage"/> with the items and the key to continue from.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="keyConditionExpression"/> is blank, or
    /// <see cref="DynamoDBQueryOptions.Limit"/> is less than 1.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keyConditionExpression"/> is <c>null</c>.
    /// </exception>
    Task<DynamoDBQueryPage> QueryPageAsync(string tableName, string keyConditionExpression,
        DynamoDBQueryOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="PutManyAsync"/> operation writes many items in batches of 25, and sends items DynamoDB left
    /// unprocessed again.
    /// </summary>
    /// <remarks>
    /// Items with the same primary key as an existing item replace it. A batch cannot have conditions, and cannot
    /// have two items with the same primary key. Each item is written on its own: the items are not one transaction.
    /// Unprocessed items, usually left when the table's throughput is exceeded, are sent again after a growing,
    /// random wait, as many times as the client's <c>MaxErrorRetry</c> setting; items still unprocessed are
    /// returned. When AWS returns an error or the call is cancelled, batches sent before it stay written, and the
    /// exception does not say which. Needs the
    /// <c>dynamodb:BatchWriteItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="items">
    /// The items, each with every attribute of the table's primary key.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBBatchWriteResult"/> with the items still unprocessed after every retry.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or an item is empty or has an attribute with no name or no value.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> or one of its items is <c>null</c>.
    /// </exception>
    Task<DynamoDBBatchWriteResult> PutManyAsync(string tableName,
        IEnumerable<IDictionary<string, AttributeValue>> items, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteManyAsync"/> operation deletes many items in batches of 25, and sends keys DynamoDB left
    /// unprocessed again. Keys with no item are skipped.
    /// </summary>
    /// <remarks>
    /// A batch cannot have conditions, and cannot have the same key twice. Unprocessed keys are sent again after a
    /// growing, random wait, as many times as the client's <c>MaxErrorRetry</c> setting; keys still unprocessed are
    /// returned. When AWS returns an error or the call is cancelled, batches sent before it stay deleted, and the
    /// exception does not say which. Needs the
    /// <c>dynamodb:BatchWriteItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="keys">
    /// The primary keys of the items to delete.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBBatchWriteResult"/> with the keys still unprocessed after every retry.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or a key does not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keys"/> or one of its keys is <c>null</c>.
    /// </exception>
    Task<DynamoDBBatchWriteResult> DeleteManyAsync(string tableName,
        IEnumerable<IDictionary<string, AttributeValue>> keys, CancellationToken cancellationToken = default);
}
