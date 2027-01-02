# Amazon DynamoDB guide

`Dactro.DynamoDB` covers the Amazon DynamoDB API so an application does not need to build AWS SDK requests itself. It
has two clients, built on the AWS SDK for .NET v4:

- `IDynamoDBItemClient` works with items: put, get, update, delete, query, scan, batch reads and writes,
  transactions, PartiQL statements and vector search.
- `IDynamoDBTableClient` manages tables: create, change and delete them, and their time to live, backups,
  point-in-time recovery, exports, imports, bulk loads, Kinesis streaming, Contributor Insights, tags, resource
  policies and replica auto scaling.

The [Amazon DynamoDB documentation](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/) is the source
for every limit and behaviour described here.

```csharp
builder.Services.AddDactro(builder.Configuration).AddDynamoDB();
```

`AddDynamoDB()` registers `IDynamoDBItemClient`, `IDynamoDBTableClient` and the AWS SDK's `IAmazonDynamoDB`. Clients
you register first are kept.

Settings with many options, such as a new table, an import or an update of a table, take the AWS SDK's own request
type (`CreateTableRequest`, `ImportTableRequest`, `UpdateTableRequest`), so every option DynamoDB has is there and the
AWS documentation applies as written.

## Items and keys

Items, keys and expression values use the AWS SDK's `AttributeValue`, in a `Dictionary<string, AttributeValue>`. The AWS
SDK for .NET offers [three programming models](https://docs.aws.amazon.com/sdk-for-net/v4/developer-guide/dynamodb-intro.html):
the low-level model, the document model and the object persistence model. Only the low-level model has every feature,
including the condition, update and key condition expressions this client needs, so the client uses it. Every DynamoDB
data type works, and the AWS documentation applies as written.

A key is the partition key attribute, and the sort key attribute when the table has one:

```csharp
var key = new Dictionary<string, AttributeValue>
{
    ["pk"] = new() { S = "CUSTOMER#1042" },
    ["sk"] = new() { S = "ORDER#00017" },
};
```

For .NET classes instead of attribute maps, use the AWS SDK's object persistence model (`DynamoDBContext`) on the
`IAmazonDynamoDB` that `AddDynamoDB()` registers.

## Errors

- **Invalid arguments** throw `ArgumentException` or `ArgumentNullException` before anything is sent: a blank table
  name or expression, an empty item, a key without one or two attributes, an attribute with no name or no value, a
  `Limit` below 1, scan segments out of range, more than 100 transaction actions, a PartiQL statement over 8,192
  characters, a new table or backup name that is not 3 to 255 letters, digits, `_`, `-` and `.`, or more than 50
  tags.
- **AWS errors** throw `AwsServiceException` with the HTTP status, the AWS error code and the request ID to give AWS
  Support. DynamoDB returns most errors as 400 with a code:

  | Error code | Meaning |
  | --- | --- |
  | `ConditionalCheckFailedException` | A `ConditionExpression` did not hold. Nothing was written. |
  | `ResourceNotFoundException` | The table or index does not exist, or is not `ACTIVE` yet. |
  | `ValidationException` | The request breaks a DynamoDB rule, such as a reserved word used without a placeholder, an item over 400 KB, or the same key twice in one batch. |
  | `AccessDeniedException` | The caller's IAM policy does not allow the action. |
  | `ProvisionedThroughputExceededException`, `ThrottlingException` | Too many requests. The AWS SDK retries these itself, as `Dactro:Retry` sets, before the error reaches you. |
  | `TransactionCanceledException` | A transaction did nothing: a condition failed or another request changed an item at the same time. The reason for each action is in the inner `TransactionCanceledException`'s `CancellationReasons`. |
  | `IdempotentParameterMismatchException` | A transaction's `clientRequestToken` was used in the last 10 minutes for a different transaction. |
  | `ResourceInUseException` | The table is being created or updated, or a table with the name already exists. |
  | `LimitExceededException` | Too many tables, indexes or backups changing at once in the account. |

- **Messages** of `AwsServiceException` carry AWS's own text, which can name attributes, values or ARNs. Log
  `ErrorCode` and `RequestId`, and do not show the message to end users.
- **Cancellation** throws `OperationCanceledException`. A write cancelled after it was sent may still have been carried
  out by DynamoDB.
- **Missing items** are not errors. `GetAsync` returns `null` and `DeleteAsync` does nothing, as DynamoDB itself does.
  On the table client, `DeleteAsync`, `DeleteBackupAsync` and `DeleteResourcePolicyAsync` do nothing for something
  that is not there, `ExistsAsync` returns `false`, and `GetResourcePolicyAsync` returns `null`; the other `Get`
  methods throw `AwsServiceException` with the not-found error code.

## Operations

| Method | What it does | IAM permission |
| --- | --- | --- |
| `PutAsync` | Writes an item, replacing one with the same key unless a condition says otherwise | `dynamodb:PutItem` |
| `GetAsync` | Reads the item with a key, or returns `null` | `dynamodb:GetItem` |
| `UpdateAsync` | Changes attributes with an update expression and returns the item after the update | `dynamodb:UpdateItem` |
| `DeleteAsync` | Deletes the item with a key; does nothing when there is none | `dynamodb:DeleteItem` |
| `QueryAsync` | Streams every item whose key matches a key condition, page by page | `dynamodb:Query` |
| `QueryPageAsync` | Reads one page and returns the key to continue from | `dynamodb:Query` |
| `PutManyAsync` | Writes many items in batches of 25, retrying unprocessed items | `dynamodb:BatchWriteItem` |
| `DeleteManyAsync` | Deletes many items in batches of 25, retrying unprocessed keys | `dynamodb:BatchWriteItem` |
| `GetManyAsync` | Reads many items by key in batches of 100, retrying unprocessed keys | `dynamodb:BatchGetItem` |
| `ScanAsync` | Streams every item of a table or index, page by page | `dynamodb:Scan` |
| `ScanPageAsync` | Reads one page of a scan and returns the key to continue from | `dynamodb:Scan` |
| `TransactWriteAsync` | Puts, updates, deletes and checks up to 100 items as one all-or-nothing write | `dynamodb:PutItem`, `dynamodb:UpdateItem`, `dynamodb:DeleteItem`, `dynamodb:ConditionCheckItem`, for the actions it has |
| `TransactGetAsync` | Reads up to 100 items as one consistent snapshot | `dynamodb:GetItem` |
| `ExecuteStatementAsync` | Runs one PartiQL statement and returns a page | `dynamodb:PartiQLSelect`, `PartiQLInsert`, `PartiQLUpdate` or `PartiQLDelete` |
| `ExecuteStatementsAsync` | Runs many PartiQL statements in batches of 25, each on its own | The PartiQL permission of each statement |
| `ExecuteTransactionAsync` | Runs up to 100 PartiQL statements as one transaction | The PartiQL permission of each statement |
| `SearchVectorsAsync` | Finds the items of a vector index nearest to a vector | `dynamodb:SearchVectors` |

Grant the actions on the ARNs of the tables your application uses, and on `table/<name>/index/*` when it queries an
index. To keep each user or tenant to their own items, add the `dynamodb:LeadingKeys` condition key, which holds the
partition key of every item a request touches, including each item of a batch
([Using IAM policy conditions for fine-grained access control](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/specifying-conditions.html)):

```json
{
  "Effect": "Allow",
  "Action": ["dynamodb:GetItem", "dynamodb:PutItem", "dynamodb:UpdateItem", "dynamodb:DeleteItem",
             "dynamodb:Query", "dynamodb:BatchWriteItem", "dynamodb:BatchGetItem"],
  "Resource": "arn:aws:dynamodb:eu-west-1:111122223333:table/orders",
  "Condition": {
    "ForAllValues:StringEquals": { "dynamodb:LeadingKeys": ["${www.amazon.com:user_id}"] }
  }
}
```

`UpdateAsync` asks for the item after the update (`ReturnValues` `ALL_NEW`). A policy that limits the
`dynamodb:ReturnValues` condition key must allow `ALL_NEW`.

`LeadingKeys` does not limit `Scan`, which reads every partition: do not grant `dynamodb:Scan` or
`dynamodb:PartiQLSelect` to a principal that must see only its own items.

## Writes and conditions

`PutAsync`, `UpdateAsync` and `DeleteAsync` take a `DynamoDBWriteOptions` with a `ConditionExpression` and the names and
values the expressions use. When the condition does not hold, nothing changes and the error code is
`ConditionalCheckFailedException`:

```csharp
try
{
    await items.PutAsync("orders", order,
        new DynamoDBWriteOptions { ConditionExpression = "attribute_not_exists(pk)" }, cancellationToken);
}
catch (AwsServiceException error) when (error.ErrorCode == "ConditionalCheckFailedException")
{
    // The order already exists.
}
```

Common conditions:

| Condition | Writes only when |
| --- | --- |
| `attribute_not_exists(pk)` | No item has the key: create, never replace |
| `attribute_exists(pk)` | An item has the key: change, never create |
| `#version = :expected` | The item is still the version you read (optimistic locking) |

Put every value in `ExpressionAttributeValues` and every name that comes from outside your code in
`ExpressionAttributeNames`. Never build an expression by joining in user input: as with SQL, the input could change
what the expression does.

Write `pk` as the name of the table's partition key. Names that are
[DynamoDB reserved words](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/ReservedWords.html), such as
`status`, `count` or `views`, need a placeholder in `ExpressionAttributeNames`, such as `#status`.

`UpdateAsync` creates the item when no item has the key, as DynamoDB's UpdateItem does. Add
`attribute_exists(pk)` to change only an existing item. It returns every attribute after the update, so a counter needs
no second read:

```csharp
var order = await items.UpdateAsync("orders", key, "SET #status = :shipped ADD #version :one",
    new DynamoDBWriteOptions
    {
        ConditionExpression = "attribute_exists(pk)",
        ExpressionAttributeNames = new() { ["#status"] = "status", ["#version"] = "version" },
        ExpressionAttributeValues = new()
        {
            [":shipped"] = new() { S = "SHIPPED" },
            [":one"] = new() { N = "1" },
        },
    }, cancellationToken);
```

`DynamoDBWriteOptions.ReturnValues` chooses what a write returns. `PutAsync` and `DeleteAsync` return `null` by
default, and the item as it was before with `ReturnValue.ALL_OLD`. `UpdateAsync` returns the whole item after the
update by default, and `UPDATED_NEW`, `ALL_OLD`, `UPDATED_OLD` or `NONE` when set. Returned values use no read
capacity.

With `ReturnValuesOnConditionCheckFailure` set to `ALL_OLD`, a write whose condition fails carries the item as it is:
it is in the `Item` of the `ConditionalCheckFailedException` kept as the `AwsServiceException`'s `InnerException`.

An item can be at most 400 KB, counting the names and values of its attributes. DynamoDB checks this and returns
`ValidationException`.

## Reads and queries

`GetAsync` is eventually consistent by default: it costs half as much, and can miss a write made just before it. Set
`DynamoDBGetOptions.ConsistentRead` to read every write that succeeded first.

`QueryAsync` streams every item of one partition that matches the key condition, in sort key order. The next page is
read only when the items before it have been enumerated, so stopping early reads nothing more:

```csharp
await foreach (var order in items.QueryAsync("orders", "pk = :pk AND begins_with(sk, :prefix)",
    new DynamoDBQueryOptions
    {
        ExpressionAttributeValues = new()
        {
            [":pk"] = new() { S = "CUSTOMER#1042" },
            [":prefix"] = new() { S = "ORDER#" },
        },
        ScanIndexForward = false,
    }, cancellationToken))
{
    // Newest order first.
}
```

### Continuation keys

To read one page now and the next one later, such as one page per request of a web API, use `QueryPageAsync`. It
returns the items and `LastEvaluatedKey`; pass that key as `ExclusiveStartKey` to continue, until it is `null`:

```csharp
var page = await items.QueryPageAsync("orders", "pk = :pk", new DynamoDBQueryOptions
{
    ExpressionAttributeValues = new() { [":pk"] = new() { S = "CUSTOMER#1042" } },
    Limit = 20,
    ExclusiveStartKey = previousPage?.LastEvaluatedKey,
}, cancellationToken);
```

What the [Query API](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_Query.html) says about pages:

- A page stops at `Limit` items read or at 1 MB, whichever comes first.
- `FilterExpression` is applied after the items are read. A page can be empty and still have a `LastEvaluatedKey`,
  when the filter left out every item it read. `QueryAsync` carries on to the next page itself.
- A `LastEvaluatedKey` does not promise more items: the next page can be empty.
- `ConsistentRead` works on the table and local secondary indexes. A global secondary index returns
  `ValidationException`.

Each page also has `Count`, the items that matched after the filter, and `ScannedCount`, the items read before it,
which is what the page's read capacity paid for. To count without reading items, set the `Select` option to
`Select.COUNT` on `QueryPageAsync` or `ScanPageAsync` and add up `Count` over the pages; `QueryAsync` and `ScanAsync`
have no items to stream then.

A `LastEvaluatedKey` holds key values from the table. Before you hand one to a client, such as in a web API's next-page
link, check that those values may be shown to it, and treat a key that comes back as untrusted input.

## Batches

`PutManyAsync` and `DeleteManyAsync` send up to 25 requests in each `BatchWriteItem` call, the most DynamoDB takes
([BatchWriteItem](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_BatchWriteItem.html)):

- Each item is written on its own. A batch is not a transaction: when AWS returns an error, or the call is cancelled,
  batches sent before it stay written, and the exception does not say which items were written. Use
  `TransactWriteAsync` for all-or-nothing writes, or make the writes safe to repeat and send them all again.
- A batch cannot have conditions, cannot update items, and cannot have the same key twice. DynamoDB rejects the whole
  batch with `ValidationException`.
- Items DynamoDB leaves unprocessed, usually because the table's throughput was exceeded, are sent again, as AWS
  recommends, after an exponential backoff with full jitter: a random wait up to 50 ms, then up to 100 ms, 200 ms and so
  on, never more than 20 seconds and never less than 1 ms. The number of retries is the client's `MaxErrorRetry`, set with
  `Dactro:Retry:MaxErrorRetry`; the AWS SDK's default is 2 in standard mode.
- Items still unprocessed after every retry are returned in `DynamoDBBatchWriteResult.UnprocessedItems`; send them
  again later.

```csharp
var result = await items.PutManyAsync("orders", orders, cancellationToken);
if (result.UnprocessedItems.Count > 0)
    logger.LogWarning("{Count} orders were not written and will be retried", result.UnprocessedItems.Count);
```

`GetManyAsync` reads up to 100 keys in each `BatchGetItem` call, with the same retries
([BatchGetItem](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_BatchGetItem.html)). Items come
back in no particular order, a key with no item adds nothing, and keys still unread are in
`DynamoDBBatchGetResult.UnprocessedKeys`. A batch cannot have the same key twice.

## Scans

`ScanAsync` and `ScanPageAsync` read every item of a table or index, and use read capacity for every item read, even
those `FilterExpression` leaves out ([Scan](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_Scan.html)).
Prefer a query when the partition key is known. Pages work as for queries.

To scan a large table faster, scan in parallel: run `TotalSegments` workers, each with its own `Segment` from 0. Set
both or neither; `TotalSegments` is 1 to 1,000,000.

```csharp
var workers = Enumerable.Range(0, 4).Select(async segment =>
{
    await foreach (var item in items.ScanAsync("orders",
        new DynamoDBScanOptions { Segment = segment, TotalSegments = 4 }, cancellationToken))
    {
        // Each item is read by exactly one worker.
    }
});
await Task.WhenAll(workers);
```

## Transactions

`TransactWriteAsync` takes the AWS SDK's `TransactWriteItem` actions, each with one `Put`, `Update`, `Delete` or
`ConditionCheck`, in one or more tables. Either every action succeeds or none does
([TransactWriteItems](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_TransactWriteItems.html)):

```csharp
await items.TransactWriteAsync(
[
    new() { Put = new() { TableName = "orders", Item = order, ConditionExpression = "attribute_not_exists(pk)" } },
    new() { Delete = new() { TableName = "carts", Key = cartKey } },
], clientRequestToken: checkoutId, cancellationToken);
```

- Up to 100 actions and 4 MB, and no two actions on the same item.
- A transaction costs twice the capacity of the same writes on their own.
- `clientRequestToken` (1 to 36 characters) makes a retry safe: the same token within 10 minutes does the
  transaction once. The same token with different actions gives `IdempotentParameterMismatchException`.
- When it fails, the error code is `TransactionCanceledException`; the inner exception's `CancellationReasons` has a
  reason for each action, in order, such as `ConditionalCheckFailed`.

`TransactGetAsync` reads up to 100 items as one snapshot, and returns them in order, with `null` for a key with no
item.

## PartiQL

`ExecuteStatementAsync` runs one [PartiQL](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/ql-reference.html)
statement. Pass every value as a parameter for a `?`:

```csharp
var page = await items.ExecuteStatementAsync("SELECT * FROM \"orders\" WHERE pk = ?",
    [new() { S = "CUSTOMER#1042" }], cancellationToken: cancellationToken);
```

- Never join user input into a statement: as with SQL, the input could change what it does.
- A `SELECT` without the partition key in its `WHERE` clause scans the whole table.
- A `SELECT` returns pages: pass `NextToken` back in `DynamoDBStatementOptions` to continue, until it is `null`. As
  with a `LastEvaluatedKey`, treat a token that comes back from a client as untrusted input.

`ExecuteStatementsAsync` runs many statements in batches of 25. Each succeeds or fails on its own: a failed statement
has an `Error` in its response, and the call still succeeds. A batch is all reads or all writes.
`ExecuteTransactionAsync` runs up to 100 statements as one transaction, with a `clientRequestToken` as above.

## Vector search

`SearchVectorsAsync` finds the items of a vector index nearest to a vector, up to `topK` (1 to 100), nearest first
([SearchVectors](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_SearchVectors.html)). Each match has
the item and its score: with `COSINE` or `EUCLIDEAN` a smaller score is nearer, with `DOT_PRODUCT` a higher one. The
vector has 1 to 4,096 numbers, as many as the index's dimension.

## Tables

`IDynamoDBTableClient` manages tables and everything set on them. Most applications create tables with infrastructure
as code; this client is for the tools, tests and migrations that do it at run time.

```csharp
var created = await tables.CreateIfNotExistsAsync(new CreateTableRequest
{
    TableName = "orders",
    BillingMode = BillingMode.PAY_PER_REQUEST,
    AttributeDefinitions = [new("pk", ScalarAttributeType.S), new("sk", ScalarAttributeType.S)],
    KeySchema = [new("pk", KeyType.HASH), new("sk", KeyType.RANGE)],
}, cancellationToken);
```

A new table is `CREATING` until `GetAsync` shows it `ACTIVE`, and takes items only then.

| Method | What it does | IAM permission |
| --- | --- | --- |
| `CreateAsync` | Creates a table; fails if the name is used | `dynamodb:CreateTable`, and `dynamodb:TagResource` with tags |
| `CreateIfNotExistsAsync` | Creates a table unless one with the name exists; returns whether it did | `dynamodb:CreateTable` |
| `GetAsync` | Reads a table's settings and status | `dynamodb:DescribeTable` |
| `ExistsAsync` | Checks whether a table exists | `dynamodb:DescribeTable` |
| `UpdateAsync` | Changes billing, throughput, indexes, streams, encryption, table class, deletion protection or replicas | `dynamodb:UpdateTable`, and the replica permissions UpdateTable lists |
| `DeleteAsync` | Deletes a table and its items; does nothing when there is none | `dynamodb:DeleteTable` |
| `GetTableNamesAsync` | Streams the names of every table in the Region | `dynamodb:ListTables` |
| `GetTimeToLiveAsync` | Reads the time-to-live setting | `dynamodb:DescribeTimeToLive` |
| `SetTimeToLiveAsync` | Turns time to live on or off | `dynamodb:UpdateTimeToLive` |
| `CreateBackupAsync` | Makes an on-demand backup | `dynamodb:CreateBackup` |
| `GetBackupAsync` | Reads a backup | `dynamodb:DescribeBackup` |
| `DeleteBackupAsync` | Deletes a backup; does nothing when there is none | `dynamodb:DeleteBackup` |
| `GetBackupsAsync` | Streams backups, by table, kind and time | `dynamodb:ListBackups` |
| `RestoreFromBackupAsync` | Creates a table from a backup | `dynamodb:RestoreTableFromBackup`, and item writes on the new table |
| `GetContinuousBackupsAsync` | Reads point-in-time recovery | `dynamodb:DescribeContinuousBackups` |
| `SetPointInTimeRecoveryAsync` | Turns point-in-time recovery on or off, for 1 to 35 days | `dynamodb:UpdateContinuousBackups` |
| `RestoreToPointInTimeAsync` | Creates a table from a table as it was at a time | `dynamodb:RestoreTableToPointInTime`, and item writes on the new table |
| `ExportAsync` | Exports a table to S3 | `dynamodb:ExportTableToPointInTime`, and writes to the bucket |
| `GetExportAsync`, `GetExportsAsync` | Read one export, stream exports | `dynamodb:DescribeExport`, `dynamodb:ListExports` |
| `ImportAsync` | Creates a table from S3 data | `dynamodb:ImportTable`, `s3:GetObject`, `s3:ListBucket`, CloudWatch Logs |
| `GetImportAsync`, `GetImportsAsync` | Read one import, stream imports | `dynamodb:DescribeImport`, `dynamodb:ListImports` |
| `StartBulkPutItemsAsync` | Starts loading items from S3 into an existing table | `dynamodb:BulkPutItems`, `dynamodb:StartBulkOperation` |
| `GetBulkOperationAsync`, `GetBulkOperationsAsync` | Read one bulk load, stream bulk loads | `dynamodb:DescribeBulkOperation`, `dynamodb:ListBulkOperations` |
| `CancelBulkOperationAsync` | Stops a bulk load | `dynamodb:CancelBulkOperation` |
| `EnableKinesisStreamingAsync` | Sends changes to a Kinesis data stream | `dynamodb:EnableKinesisStreamingDestination` |
| `UpdateKinesisStreamingAsync` | Changes the time precision of those records | `dynamodb:UpdateKinesisStreamingDestination` |
| `DisableKinesisStreamingAsync` | Stops sending changes | `dynamodb:DisableKinesisStreamingDestination` |
| `GetKinesisStreamingDestinationsAsync` | Reads the streams a table sends to | `dynamodb:DescribeKinesisStreamingDestination` |
| `GetContributorInsightsAsync` | Reads Contributor Insights of a table or index | `dynamodb:DescribeContributorInsights` |
| `SetContributorInsightsAsync` | Turns Contributor Insights on or off | `dynamodb:UpdateContributorInsights` |
| `GetContributorInsightsSummariesAsync` | Streams Contributor Insights of every table | `dynamodb:ListContributorInsights` |
| `GetTagsAsync` | Reads a resource's tags | `dynamodb:ListTagsOfResource` |
| `AddTagsAsync` | Adds or replaces up to 50 tags | `dynamodb:TagResource` |
| `RemoveTagsAsync` | Removes tags | `dynamodb:UntagResource` |
| `GetResourcePolicyAsync` | Reads a table's or stream's policy, or returns `null` | `dynamodb:GetResourcePolicy` |
| `SetResourcePolicyAsync` | Creates or replaces that policy | `dynamodb:PutResourcePolicy` |
| `DeleteResourcePolicyAsync` | Removes that policy; does nothing when there is none | `dynamodb:DeleteResourcePolicy` |
| `GetReplicaAutoScalingAsync` | Reads a global table's replica auto scaling | `dynamodb:DescribeTableReplicaAutoScaling` |
| `UpdateReplicaAutoScalingAsync` | Changes it | `dynamodb:UpdateTableReplicaAutoScaling` |
| `GetLimitsAsync` | Reads the account's capacity limits in the Region | `dynamodb:DescribeLimits` |

Things to know:

- **Global tables.** Add or remove a replica Region with `UpdateAsync` and `ReplicaUpdates`, the current version of
  global tables (2019.11.21).
- **Time to live.** The attribute holds a Unix time in seconds; expired items are deleted in the background within a
  few days, at no cost. A change takes up to an hour, and another change in that hour returns `ValidationException`.
- **Restores** create a new table. Auto scaling, IAM policies, alarms, tags, streams and time to live are not
  restored.
- **Resource policies** are eventually consistent: for a few minutes after a change, DynamoDB may still apply, and
  `GetResourcePolicyAsync` may still return, the one before. Pass the revision you read as `expectedRevisionId` so a
  change made in between is not lost; a mismatch returns `PolicyNotFoundException`. A policy that takes away the
  caller's own access to change it is refused unless `confirmRemoveSelfResourceAccess` is `true`. `DeleteResourcePolicyAsync` with
  an `expectedRevisionId` throws on a mismatch; without one, it does nothing when there is no policy.
- **Deletes that do nothing.** `DeleteAsync` and `DeleteBackupAsync` do nothing for a name that is not found, so a
  wrong name, Region or account also looks like success. Check `ExistsAsync` first where that matters.
- **`CreateIfNotExistsAsync`** returns `false` for any table with the name, even one being deleted. Check
  `GetAsync` when the table must be usable.
- **Exports** need point-in-time recovery on, and read no table capacity.
## Not covered, and why

Every operation of the DynamoDB API is covered except the ones below, and every request option except the ones in
the second table.

| Operation | Why |
| --- | --- |
| `CreateGlobalTable`, `UpdateGlobalTable`, `DescribeGlobalTable`, `ListGlobalTables`, `UpdateGlobalTableSettings`, `DescribeGlobalTableSettings` | Global tables version 2017.11.29, which AWS calls legacy and says should be avoided for new global tables. Use `UpdateAsync` with `ReplicaUpdates`. |
| `DescribeEndpoints` | Used by the AWS SDK itself for endpoint discovery; it returns only Regional endpoint information. |
| Typed .NET objects | The AWS SDK's object persistence model (`DynamoDBContext`) already maps classes to items. |

| Request option | Why |
| --- | --- |
| `ReturnConsumedCapacity`, `ReturnItemCollectionMetrics` | Metrics, not results. CloudWatch reports consumed capacity per table and index; call `IAmazonDynamoDB` for it per request. |
| Several tables in one `BatchWriteItem` or `BatchGetItem`, or puts and deletes mixed in one batch | Each batch method works on one table, with one kind of write. One call per table writes and reads the same items; only the number of round trips differs. |
| Page sizes of lists (`Limit` of ListTables and ListBackups, `MaxResults` of ListExports, ListContributorInsights and ListBulkOperations, `PageSize` of ListImports) | The `Get...sAsync` methods stream every entry, so the page size changes only how many requests are sent. |
| `AttributesToGet`, `KeyConditions`, `QueryFilter`, `ScanFilter`, `Expected`, `ConditionalOperator` | AWS calls these legacy parameters and recommends the expressions that replace them, which the options have. |

All of these stay available on `IAmazonDynamoDB`.

## Testing

Unit tests replace `IAmazonDynamoDB` with a test double. Integration tests run against
[AWS Emulator](https://aws.amazon.com/products/developer-tools/emulator/), started by `./scripts/test.sh`; each test
class creates a table of its own and deletes it afterwards. Against the emulator they cover items, queries, scans,
batches, transactions, PartiQL, and tables with time to live, backups, point-in-time recovery, Contributor Insights and
limits.

These are checked by unit tests only:

- IAM permissions, which the emulator does not evaluate.
- Batch retries, because the emulator never leaves items unprocessed.
- Tags, because the emulator's answer to `TagResource` fails the AWS SDK's CRC32 check.
- Resource policies, whose eventual consistency makes a read-back test slow and unreliable.
- Restores, exports, imports, bulk loads, Kinesis streaming, replica auto scaling and vector search, which need S3,
  Kinesis, other Regions or a vector index.
