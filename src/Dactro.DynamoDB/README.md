# Dactro.DynamoDB

Amazon DynamoDB items for .NET applications, without building AWS SDK requests yourself.

`IDynamoDBItemClient` puts, gets, updates and deletes items, with conditions for writes that must not overwrite or must
match the version you read. It streams queries page by page, or returns one page and the key to continue from, and it
writes many items in batches of 25, sending items DynamoDB left unprocessed again after a growing, random wait.

Items use the AWS SDK's `AttributeValue`, so every DynamoDB data type works and the AWS documentation applies as
written. AWS errors arrive as `AwsServiceException`.

## Install

```sh
dotnet add package Dactro.DynamoDB
```

## Register

```csharp
builder.Services.AddDactro(builder.Configuration).AddDynamoDB();
```

This registers `IDynamoDBItemClient` and the AWS SDK's `IAmazonDynamoDB`. A client you register first is kept.

## Use

```csharp
public sealed class Orders(IDynamoDBItemClient items)
{
    public Task PlaceAsync(string customerId, string orderId, decimal total, CancellationToken cancellationToken) =>
        items.PutAsync("orders", new Dictionary<string, AttributeValue>
        {
            ["pk"] = new() { S = $"CUSTOMER#{customerId}" },
            ["sk"] = new() { S = $"ORDER#{orderId}" },
            ["total"] = new() { N = total.ToString(CultureInfo.InvariantCulture) },
        },
        // Only a new order: an existing one is kept and AWS returns ConditionalCheckFailedException.
        new DynamoDBWriteOptions { ConditionExpression = "attribute_not_exists(pk)" }, cancellationToken);

    public IAsyncEnumerable<Dictionary<string, AttributeValue>> GetAllAsync(string customerId,
        CancellationToken cancellationToken) =>
        items.QueryAsync("orders", "pk = :pk", new DynamoDBQueryOptions
        {
            ExpressionAttributeValues = new() { [":pk"] = new() { S = $"CUSTOMER#{customerId}" } },
        }, cancellationToken);
}
```

The [DynamoDB guide](https://github.com/Clifftech123/Dactro/blob/main/docs/dynamodb.md) covers every operation, its
options and limits, and the IAM permissions it needs.
