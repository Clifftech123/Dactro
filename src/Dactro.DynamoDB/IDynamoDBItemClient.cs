namespace Dactro.DynamoDB;

/// <summary>
/// Puts, gets, updates, deletes, queries and scans items in Amazon DynamoDB tables; reads and writes many items in
/// batches and transactions; runs PartiQL statements; and searches vector indexes.
/// </summary>
/// <remarks>
/// Register it with <c>AddDynamoDB()</c>. The guide is at
/// https://github.com/Clifftech123/Dactro/blob/main/docs/dynamodb.md.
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
    /// A <see cref="Dictionary{TKey, TValue}"/> of the item this one replaced, when
    /// <see cref="DynamoDBWriteOptions.ReturnValues"/> is <see cref="ReturnValue.ALL_OLD"/> and there was one;
    /// otherwise <c>null</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="item"/> is empty or has an attribute with no name
    /// or no value.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="item"/> is <c>null</c>.
    /// </exception>
    Task<Dictionary<string, AttributeValue>?> PutAsync(string tableName, IDictionary<string, AttributeValue> item,
        DynamoDBWriteOptions? options = null, CancellationToken cancellationToken = default);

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
    /// A <see cref="Dictionary{TKey, TValue}"/> of every attribute of the item after the update, or what
    /// <see cref="DynamoDBWriteOptions.ReturnValues"/> asks for instead; empty with <see cref="ReturnValue.NONE"/>.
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
    /// A <see cref="Dictionary{TKey, TValue}"/> of the deleted item, when
    /// <see cref="DynamoDBWriteOptions.ReturnValues"/> is <see cref="ReturnValue.ALL_OLD"/> and there was one;
    /// otherwise <c>null</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="key"/> does not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="key"/> is <c>null</c>.
    /// </exception>
    Task<Dictionary<string, AttributeValue>?> DeleteAsync(string tableName, IDictionary<string, AttributeValue> key,
        DynamoDBWriteOptions? options = null, CancellationToken cancellationToken = default);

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
    /// Pass the page's <see cref="DynamoDBItemPage.LastEvaluatedKey"/> as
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
    /// A <see cref="DynamoDBItemPage"/> with the items and the key to continue from.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="keyConditionExpression"/> is blank, or
    /// <see cref="DynamoDBQueryOptions.Limit"/> is less than 1.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keyConditionExpression"/> is <c>null</c>.
    /// </exception>
    Task<DynamoDBItemPage> QueryPageAsync(string tableName, string keyConditionExpression,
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

    /// <summary>
    /// The <see cref="GetManyAsync"/> operation reads many items by key, in batches of 100, and reads keys DynamoDB
    /// left unread again.
    /// </summary>
    /// <remarks>
    /// Items come back in no particular order, and a key with no item adds nothing. A batch cannot have the same key
    /// twice. Unread keys, usually left when the table's throughput is exceeded or a response passes 16 MB, are sent
    /// again after a growing, random wait, as many times as the client's <c>MaxErrorRetry</c> setting; keys still
    /// unread are returned. Needs the <c>dynamodb:BatchGetItem</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="keys">
    /// The primary keys of the items to read.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBGetOptions"/> for consistent reads and the attributes to return.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBBatchGetResult"/> with the items found and the keys still unread.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or a key does not have one or two attributes.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="keys"/> or one of its keys is <c>null</c>.
    /// </exception>
    Task<DynamoDBBatchGetResult> GetManyAsync(string tableName, IEnumerable<IDictionary<string, AttributeValue>> keys,
        DynamoDBGetOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ScanAsync"/> operation streams every item of a table or index, reading one page at a time.
    /// </summary>
    /// <remarks>
    /// A scan reads the whole table and uses read capacity for every item, even those the filter leaves out; prefer
    /// <see cref="QueryAsync"/> when the partition key is known. For a large table, scan in parallel: give each worker
    /// its own <see cref="DynamoDBScanOptions.Segment"/> of <see cref="DynamoDBScanOptions.TotalSegments"/>. Needs the
    /// <c>dynamodb:Scan</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBScanOptions"/> for an index, a filter, the page size and parallel segments.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of items, in no particular order.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, <see cref="DynamoDBScanOptions.Limit"/> is less than 1, or the segments
    /// are not valid.
    /// </exception>
    IAsyncEnumerable<Dictionary<string, AttributeValue>> ScanAsync(string tableName,
        DynamoDBScanOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ScanPageAsync"/> operation reads one page of a table or index, and the key to continue from.
    /// </summary>
    /// <remarks>
    /// Pass the page's <see cref="DynamoDBItemPage.LastEvaluatedKey"/> as
    /// <see cref="DynamoDBScanOptions.ExclusiveStartKey"/> to read the next page; it is <c>null</c> after the last one.
    /// Needs the <c>dynamodb:Scan</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBScanOptions"/> for where to continue, an index, a filter and the page size.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBItemPage"/> with the items and the key to continue from.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, <see cref="DynamoDBScanOptions.Limit"/> is less than 1, or the segments
    /// are not valid.
    /// </exception>
    Task<DynamoDBItemPage> ScanPageAsync(string tableName, DynamoDBScanOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="TransactWriteAsync"/> operation puts, updates, deletes and checks up to 100 items, in one or more
    /// tables, as one all-or-nothing transaction.
    /// </summary>
    /// <remarks>
    /// When any condition fails or another request changes one of the items at the same time, nothing is written and
    /// the <see cref="AwsServiceException.ErrorCode"/> is <c>TransactionCanceledException</c>; the reason for each
    /// action is in <c>CancellationReasons</c> of the <see cref="TransactionCanceledException"/> kept as
    /// <see cref="Exception.InnerException"/>. The request can be at most 4 MB, and no two actions can touch the same
    /// item. Send the same <paramref name="clientRequestToken"/> to retry safely for 10 minutes. Needs the
    /// <c>dynamodb:PutItem</c>, <c>dynamodb:UpdateItem</c>, <c>dynamodb:DeleteItem</c> and
    /// <c>dynamodb:ConditionCheckItem</c> permissions for the actions it has.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="actions">
    /// The AWS SDK's <see cref="TransactWriteItem"/> actions, each with exactly one of <c>Put</c>, <c>Update</c>,
    /// <c>Delete</c> and <c>ConditionCheck</c>.
    /// </param>
    /// <param name="clientRequestToken">
    /// Optional token of 1 to 36 characters that makes a retry of the same transaction safe.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the transaction is written.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="actions"/> does not have 1 to 100 actions, an action does not set exactly one kind, or <paramref
    /// name="clientRequestToken"/> is longer than 36 characters.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="actions"/> or one of its actions is <c>null</c>.
    /// </exception>
    Task TransactWriteAsync(IEnumerable<TransactWriteItem> actions, string? clientRequestToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="TransactGetAsync"/> operation reads up to 100 items, in one or more tables, as one consistent
    /// snapshot.
    /// </summary>
    /// <remarks>
    /// When another transaction is writing one of the items, nothing is read and the
    /// <see cref="AwsServiceException.ErrorCode"/> is <c>TransactionCanceledException</c>. The items together can be at
    /// most 4 MB. Needs the <c>dynamodb:GetItem</c> permission on each table.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="items">
    /// The AWS SDK's <see cref="TransactGetItem"/> reads, each with a <c>Get</c> that names a table and a key.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A list of the items in the order of <paramref name="items"/>, with <c>null</c> for a key that has no item.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="items"/> does not have 1 to 100 reads, or a read has no <c>Get</c>.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="items"/> is <c>null</c>.
    /// </exception>
    Task<IReadOnlyList<Dictionary<string, AttributeValue>?>> TransactGetAsync(IEnumerable<TransactGetItem> items,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExecuteStatementAsync"/> operation runs one PartiQL statement, such as <c>SELECT * FROM "orders"
    /// WHERE pk = ?</c>, and returns one page of what it read.
    /// </summary>
    /// <remarks>
    /// Pass values as <paramref name="parameters"/> for each <c>?</c>; never join user input into the statement. A
    /// <c>SELECT</c> returns pages: pass the page's <see cref="DynamoDBStatementPage.NextToken"/> as
    /// <see cref="DynamoDBStatementOptions.NextToken"/> to continue. A <c>SELECT</c> without the partition key in its
    /// <c>WHERE</c> clause scans the whole table. Needs the permission of what the statement does:
    /// <c>dynamodb:PartiQLSelect</c>, <c>dynamodb:PartiQLInsert</c>, <c>dynamodb:PartiQLUpdate</c> or
    /// <c>dynamodb:PartiQLDelete</c>.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="statement">
    /// The PartiQL statement, 1 to 8,192 characters, with a <c>?</c> for each parameter.
    /// </param>
    /// <param name="parameters">
    /// Optional values for the <c>?</c> placeholders, in order.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBStatementOptions"/> for consistent reads, the page size and where to continue.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBStatementPage"/> with the items read and the token to continue from.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="statement"/> is blank or longer than 8,192 characters, or
    /// <see cref="DynamoDBStatementOptions.Limit"/> is less than 1.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="statement"/> is <c>null</c>.
    /// </exception>
    Task<DynamoDBStatementPage> ExecuteStatementAsync(string statement, IEnumerable<AttributeValue>? parameters = null,
        DynamoDBStatementOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExecuteStatementsAsync"/> operation runs many PartiQL statements in batches of 25, and returns
    /// what happened to each one.
    /// </summary>
    /// <remarks>
    /// Each statement succeeds or fails on its own: a failed statement has an <c>Error</c> in its response, and the
    /// call still succeeds. A batch is either all reads or all writes, and every statement names the partition key.
    /// Needs the PartiQL permission of each statement.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="statements">
    /// The AWS SDK's <see cref="BatchStatementRequest"/> statements.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A list of the AWS SDK's <see cref="BatchStatementResponse"/>, one for each statement, in order.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A statement is blank or longer than 8,192 characters.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="statements"/> or one of its statements is <c>null</c>.
    /// </exception>
    Task<IReadOnlyList<BatchStatementResponse>> ExecuteStatementsAsync(IEnumerable<BatchStatementRequest> statements,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExecuteTransactionAsync"/> operation runs up to 100 PartiQL statements as one all-or-nothing
    /// transaction.
    /// </summary>
    /// <remarks>
    /// The statements are either all reads or all writes. When one fails, none takes effect and the
    /// <see cref="AwsServiceException.ErrorCode"/> is <c>TransactionCanceledException</c>. Send the same <paramref
    /// name="clientRequestToken"/> to retry safely. Needs the PartiQL permission of each statement.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="statements">
    /// The AWS SDK's <see cref="ParameterizedStatement"/> statements.
    /// </param>
    /// <param name="clientRequestToken">
    /// Optional token of 1 to 36 characters that makes a retry of the same transaction safe.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A list of the items read, in the order of <paramref name="statements"/>, with <c>null</c> where nothing was
    /// read, as for a write.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="statements"/> does not have 1 to 100 statements, a statement is blank or too long, or <paramref
    /// name="clientRequestToken"/> is longer than 36 characters.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="statements"/> or one of its statements is <c>null</c>.
    /// </exception>
    Task<IReadOnlyList<Dictionary<string, AttributeValue>?>> ExecuteTransactionAsync(
        IEnumerable<ParameterizedStatement> statements, string? clientRequestToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SearchVectorsAsync"/> operation finds the items of a vector index nearest to a search vector.
    /// </summary>
    /// <remarks>
    /// Up to <paramref name="topK"/> items come back, nearest first by the index's distance metric. Needs the
    /// <c>dynamodb:SearchVectors</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="indexName">
    /// The name of the vector index.
    /// </param>
    /// <param name="searchVector">
    /// The vector to search near, 1 to 4,096 values, with as many values as the index's dimension.
    /// </param>
    /// <param name="topK">
    /// The most items to return, from 1 to 100.
    /// </param>
    /// <param name="options">
    /// Optional <see cref="DynamoDBVectorSearchOptions"/> for a condition and the attributes to return.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A list of <see cref="DynamoDBVectorMatch"/>, each with an item and its score.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="indexName"/> is blank, or <paramref name="searchVector"/> does
    /// not have 1 to 4,096 values.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="searchVector"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="topK"/> is not from 1 to 100.
    /// </exception>
    Task<IReadOnlyList<DynamoDBVectorMatch>> SearchVectorsAsync(string tableName, string indexName,
        IEnumerable<AttributeValue> searchVector, int topK, DynamoDBVectorSearchOptions? options = null,
        CancellationToken cancellationToken = default);
}
