<p align="center">
  <img src="assets/brand/banner.png" width="100%" alt="Dactro: the .NET toolkit for AWS">
</p>

<p align="center">
  <a href="https://github.com/Clifftech123/Dactro/actions/workflows/build.yml"><img alt="Build status" src="https://github.com/Clifftech123/Dactro/actions/workflows/build.yml/badge.svg"></a>
  <img alt=".NET 10 and 11" src="https://img.shields.io/badge/.NET-10%20%7C%2011-FF9900?labelColor=232F3E">
  <img alt="AWS SDK for .NET v4" src="https://img.shields.io/badge/AWS_SDK-v4-FF9900?labelColor=232F3E">
  <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-146EB4?labelColor=232F3E"></a>
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#quick-start">Quick start</a> ·
  <a href="#packages">Packages</a> ·
  <a href="#configuration">Configuration</a> ·
  <a href="#contributing">Contributing</a>
</p>

**Dactro** is a .NET toolkit for working with AWS. It has everything you need to connect to AWS services and start using them.

## Install

**1. Install the core package.** Every service is built on it.

```sh
dotnet add package Dactro.Core
```

**2. Add the services you need.** For example:

```sh
dotnet add package Dactro.S3
dotnet add package Dactro.SQS
dotnet add package Dactro.DynamoDB
```

Or install everything with one package:

```sh
dotnet add package Dactro
```

All packages support .NET 10 and .NET 11.

## Quick start

**1. Register the services.**

```csharp
using Dactro;

builder.Services.AddDactro(builder.Configuration)
    .AddSQS()
    .AddDynamoDB();
```

**2. Inject the AWS client and use it.**

```csharp
using Amazon.SQS;

public sealed class OrderPublisher(IAmazonSQS queues)
{
    public Task PublishAsync(string queueUrl, string order, CancellationToken cancellationToken) =>
        queues.SendMessageAsync(queueUrl, order, cancellationToken);
}
```

With the `Dactro` package, `AddAllAwsServices()` registers every service at once.

## Packages

| Package | Register | Inject |
| --- | --- | --- |
| Dactro.Core | `AddDactro(configuration)` | Installed with every service |
| Dactro | `AddAllAwsServices()` | All the clients below |
| Dactro.S3 | `AddS3()` | `IS3StorageClient`, `IS3BucketClient`, `IAmazonS3` |
| Dactro.DynamoDB | `AddDynamoDB()` | `IDynamoDBItemClient`, `IDynamoDBTableClient`, `IAmazonDynamoDB` |
| Dactro.SQS | `AddSQS()` | `IAmazonSQS` |
| Dactro.SNS | `AddSNS()` | `IAmazonSimpleNotificationService` |
| Dactro.EventBridge | `AddEventBridge()` | `IAmazonEventBridge` |
| Dactro.Cognito | `AddCognito()` | `IAmazonCognitoIdentityProvider` |
| Dactro.SES | `AddSES()` | `IAmazonSimpleEmailServiceV2` |
| Dactro.SecretsManager | `AddSecretsManager()` | `IAmazonSecretsManager` |
| Dactro.ParameterStore | `AddParameterStore()` | `IAmazonSimpleSystemsManagement` |
| Dactro.Lambda | `AddLambda()` | `IAmazonLambda` |

## Configuration

### Region and credentials

Dactro uses the standard AWS SDK settings for the region and credentials: environment variables, your AWS profile, or the role of the machine your app runs on. Keep access keys out of source control.

### Store files in S3

`IS3StorageClient` uploads and downloads objects of any size, transfers directories, copies, moves, lists and deletes objects, manages their versions, tags, ACLs, Object Lock and annotations, and creates presigned URLs and forms. `IS3BucketClient` creates, lists and deletes buckets and manages every bucket setting. AWS limits are checked before a request is sent, and AWS errors arrive as `AwsServiceException`.

```csharp
using Dactro;
using Dactro.S3;

builder.Services.AddDactro(builder.Configuration).AddS3();

public sealed class DocumentStore(IS3StorageClient storage)
{
    public Task SaveAsync(string key, Stream content, CancellationToken cancellationToken) =>
        storage.UploadAsync("contoso-documents", key, content,
            new S3UploadOptions { ContentType = "application/pdf", Overwrite = false }, cancellationToken);
}
```

The [S3 guide](docs/s3.md) covers every operation, its options and the IAM permissions it needs.

### Store items in DynamoDB

`IDynamoDBItemClient` puts, gets, updates and deletes items, with conditions for writes that must not overwrite or must match the version you read. It streams queries and scans page by page, or returns one page and the key to continue from, reads and writes many items in batches that retry what DynamoDB left unprocessed, and runs transactions, PartiQL statements and vector searches. `IDynamoDBTableClient` manages tables, with their time to live, backups, point-in-time recovery, exports, imports, streaming, tags and policies. Items use the AWS SDK's `AttributeValue`, and AWS errors arrive as `AwsServiceException`.

```csharp
using Amazon.DynamoDBv2.Model;
using Dactro;
using Dactro.DynamoDB;

builder.Services.AddDactro(builder.Configuration).AddDynamoDB();

public sealed class OrderStore(IDynamoDBItemClient items)
{
    public Task<Dictionary<string, AttributeValue>?> GetAsync(string customerId, string orderId,
        CancellationToken cancellationToken) =>
        items.GetAsync("orders", new Dictionary<string, AttributeValue>
        {
            ["pk"] = new() { S = $"CUSTOMER#{customerId}" },
            ["sk"] = new() { S = $"ORDER#{orderId}" },
        }, cancellationToken: cancellationToken);
}
```

The [DynamoDB guide](docs/dynamodb.md) covers every operation, its options and the IAM permissions it needs.

### Your own AWS client

Register the client before Dactro, and Dactro uses it. For an AWS service without a Dactro package, use `AddAwsClient<TClient>(factory)`.

## Contributing

Bug reports, fixes and new services are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) and [the architecture notes](docs/architecture.md), and [SECURITY.md](SECURITY.md) before reporting a security problem.

## License

Dactro is released under the [MIT license](LICENSE) and maintained by [Isaiah Clifford Opoku](https://github.com/Clifftech123). It is an independent community project, not affiliated with AWS.
