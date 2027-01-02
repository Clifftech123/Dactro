# Amazon DynamoDB guide

`Dactro.DynamoDB` covers Amazon DynamoDB items so an application does not need to build AWS SDK requests itself. Its
client, `IDynamoDBItemClient`, is built on the AWS SDK for .NET v4 and puts, gets, updates, deletes, queries and
batch-writes items.

The [Amazon DynamoDB documentation](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/) is the source
for every limit and behaviour described here.

```csharp
builder.Services.AddDactro(builder.Configuration).AddDynamoDB();
```

`AddDynamoDB()` registers `IDynamoDBItemClient` and the AWS SDK's `IAmazonDynamoDB`. Clients you register first are
kept.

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
  query `Limit` below 1.
- **AWS errors** throw `AwsServiceException` with the HTTP status, the AWS error code and the request ID to give AWS
  Support. DynamoDB returns most errors as 400 with a code:

  | Error code | Meaning |
  | --- | --- |
  | `ConditionalCheckFailedException` | A `ConditionExpression` did not hold. Nothing was written. |
  | `ResourceNotFoundException` | The table or index does not exist, or is not `ACTIVE` yet. |
  | `ValidationException` | The request breaks a DynamoDB rule, such as a reserved word used without a placeholder, an item over 400 KB, or the same key twice in one batch. |
  | `AccessDeniedException` | The caller's IAM policy does not allow the action. |
  | `ProvisionedThroughputExceededException`, `ThrottlingException` | Too many requests. The AWS SDK retries these itself, as `Dactro:Retry` sets, before the error reaches you. |

- **Cancellation** throws `OperationCanceledException`. A write cancelled after it was sent may still have been carried
  out by DynamoDB.
- **Missing items** are not errors. `GetAsync` returns `null` and `DeleteAsync` does nothing, as DynamoDB itself does.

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

Grant the actions on the ARNs of the tables your application uses, and on `table/<name>/index/*` when it queries an
index. To keep each user or tenant to their own items, add the `dynamodb:LeadingKeys` condition key, which holds the
partition key of every item a request touches, including each item of a batch
([Using IAM policy conditions for fine-grained access control](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/specifying-conditions.html)):

```json
{
  "Effect": "Allow",
  "Action": ["dynamodb:GetItem", "dynamodb:PutItem", "dynamodb:UpdateItem", "dynamodb:DeleteItem",
             "dynamodb:Query", "dynamodb:BatchWriteItem"],
  "Resource": "arn:aws:dynamodb:eu-west-1:111122223333:table/orders",
  "Condition": {
    "ForAllValues:StringEquals": { "dynamodb:LeadingKeys": ["${www.amazon.com:user_id}"] }
  }
}
```

`UpdateAsync` asks for the item after the update (`ReturnValues` `ALL_NEW`). A policy that limits the
`dynamodb:ReturnValues` condition key must allow `ALL_NEW`.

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

A `LastEvaluatedKey` holds key values from the table. Before you hand one to a client, such as in a web API's next-page
link, check that those values may be shown to it, and treat a key that comes back as untrusted input.

## Batches

`PutManyAsync` and `DeleteManyAsync` send up to 25 requests in each `BatchWriteItem` call, the most DynamoDB takes
([BatchWriteItem](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_BatchWriteItem.html)):

- Each item is written on its own. A batch is not a transaction: when AWS returns an error, or the call is cancelled,
  batches sent before it stay written, and the exception does not say which items were written. Use
  `TransactWriteItems` on `IAmazonDynamoDB` for all-or-nothing writes, or make the writes safe to repeat and send them
  all again.
- A batch cannot have conditions, cannot update items, and cannot have the same key twice. DynamoDB rejects the whole
  batch with `ValidationException`.
- Items DynamoDB leaves unprocessed, usually because the table's throughput was exceeded, are sent again, as AWS
  recommends, after an exponential backoff with full jitter: a random wait up to 50 ms, then up to 100 ms, 200 ms and so
  on, never more than 20 seconds. The number of retries is the client's `MaxErrorRetry`, set with
  `Dactro:Retry:MaxErrorRetry`; the AWS SDK's default is 2 in standard mode.
- Items still unprocessed after every retry are returned in `DynamoDBBatchWriteResult.UnprocessedItems`; send them
  again later.

```csharp
var result = await items.PutManyAsync("orders", orders, cancellationToken);
if (result.UnprocessedItems.Count > 0)
    logger.LogWarning("{Count} orders were not written and will be retried", result.UnprocessedItems.Count);
```

## Not covered, and why

| Operation | Why |
| --- | --- |
| Table and index management (`CreateTable`, `UpdateTable`, `DeleteTable`) | Tables are provisioned with infrastructure as code, not at run time. Use `IAmazonDynamoDB` when you must. |
| `Scan` | Reads the whole table; a key-based query is almost always the right design. Use `IAmazonDynamoDB` for the rare exception. |
| Transactions (`TransactWriteItems`, `TransactGetItems`), `BatchGetItem`, PartiQL | Not part of this package's first use case. Use `IAmazonDynamoDB`. |
| Typed .NET objects | The AWS SDK's object persistence model (`DynamoDBContext`) already maps classes to items. |

## Testing

Unit tests replace `IAmazonDynamoDB` with a test double. Integration tests run against
[AWS Emulator](https://aws.amazon.com/products/developer-tools/emulator/), started by `./scripts/test.sh`; each test
class creates a table of its own and deletes it afterwards. The emulator does not evaluate IAM policies, so permissions
are not tested there, and it does not leave items unprocessed, so the batch retries are checked by unit tests only.
