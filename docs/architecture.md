# Dactro architecture

Dactro is a collection of .NET integrations for AWS. Applications own their host, configuration, credentials policy and resource provisioning. Each module uses its official SDK and keeps service-specific behavior visible.

## Current dependency graph

```mermaid
graph TD
  App[Application] --> Full[Dactro]
  App --> Selected[Individual modules]
  Full --> Modules[Ten AWS service modules]
  Selected --> Core[Dactro.Core]
  Selected --> AWS[Official service SDK]
  Modules --> Core
  Modules --> AWS
```

Dactro.Core holds the settings every client shares, read from the `Dactro` section: Region, service URL and retries. They are checked at startup and copied into each SDK client config through AddAwsClient. AWS errors surface as AwsServiceException with the status, error code and request ID. The full package composes ten lazy client registrations. Every module is independently installable. The full package excludes test, CLI and dashboard dependencies.

Core binds a required section to a typed options class using the [.NET options pattern](https://learn.microsoft.com/en-us/dotnet/core/extensions/options). A missing section fails registration. Data annotations are checked at host startup or on first options access. Annotate required resources explicitly. These checks cannot establish ownership, existence, bucket naming compliance or permissions. Use one options type per section. Multiple sections bound to the same type share default options and are unsupported.

Dactro.S3 registers the AWS SDK's `IAmazonS3` and two clients on top of it: `IS3StorageClient` for objects and `IS3BucketClient` for buckets and their settings, so neither grows into one type with a hundred methods. This follows the [Azure SDK for .NET guidelines](https://azure.github.io/azure-sdk/dotnet_introduction.html), which give each level of a service, such as the account and the container, a client of its own. A client registered before `AddS3()` is kept. Each method checks its arguments against the limits in the Amazon S3 documentation, builds the SDK request with a mapper in `Internal/`, sends it, and maps the response back to a Dactro model. Settings with many options, such as lifecycle or replication rules, use the AWS SDK's own types: wrapping them would copy hundreds of fields without making them simpler, and the AWS documentation would no longer match. Large transfers use the SDK's `TransferUtility`, which uploads and downloads parts in parallel. AWS errors become `AwsServiceException`. Credentials come from the [AWS SDK v4 credential chain](https://docs.aws.amazon.com/sdk-for-net/v4/developer-guide/creds-assign.html); none are kept in Dactro settings. The [S3 guide](s3.md) lists each operation and its permissions.

Dactro.DynamoDB registers the AWS SDK's `IAmazonDynamoDB` and two clients on top of it, as Dactro.S3 does: `IDynamoDBItemClient` for items (put, get, update, delete, query, scan, batch reads and writes, transactions, PartiQL and vector search) and `IDynamoDBTableClient` for tables and their settings. Settings with many options, such as a new table or an import, take the SDK's own request types, so no DynamoDB option is lost. Items, keys and expression values use the SDK's `AttributeValue`, because only the SDK's low-level model has condition, update and key condition expressions, and wrapping the type would hide the AWS documentation's examples. Queries stream pages as `IAsyncEnumerable<T>`, or return one page with its `LastEvaluatedKey` so a caller can continue later. Batch reads and writes send unprocessed keys and items again with exponential backoff and full jitter, as the BatchWriteItem reference recommends, as many times as the client's `MaxErrorRetry`, and return what is still left. `GetAsync` returns `null` for a key with no item, and `PutAsync` and `UpdateAsync` keep the SDK's verbs and their create-or-replace behaviour: DynamoDB answers a missing item with an empty response, not an error, and the AWS documentation describes these operations by those names. Only the legacy global tables operations (version 2017.11.29) and `DescribeEndpoints` are left out. As `IS3BucketClient` does for buckets, `IDynamoDBTableClient` creates or deletes a table only when the application calls it; Dactro never provisions on its own. `GetResourcePolicyAsync` returns `null` when there is no policy, like S3's `GetPolicyAsync`, because having none is a normal state, not an error. Tags use `AddTagsAsync` and `RemoveTagsAsync`, not S3's `SetTagsAsync` and `DeleteTagsAsync`, because DynamoDB's `TagResource` merges tags into those already there instead of replacing them. `GetContributorInsightsAsync` returns its own record, because the SDK's response carries the failure as a nested exception type. `DynamoDBQueryPage` was renamed `DynamoDBItemPage` before the first release, because scans return the same page. The [DynamoDB guide](dynamodb.md) lists each operation and its permissions.

## Folder layout

One package for each AWS service. Each package has a unit test project, and an integration test project once it talks
to AWS. Unit and integration tests live in separate projects, as Microsoft recommends, so the unit tests never depend
on infrastructure and each set can run alone. A test project mirrors the folders of the package it tests, and each
test is named after the method, the scenario and the expected result, such as `UploadAsync_OverwriteOff_SendsIfNoneMatch`.

```text
src/Dactro.<Service>/
  I<Service><What>Client.cs     the whole public API, in one place
  <Service><What>Client.cs      the client; larger ones add one file per area
  Configuration/                Add...() and settings
  Models/                       data users pass in and get back
  Internal/                     helpers users never see, one job each
  README.md
tests/
  Shared/                       test data shared by every test project
  UnitTests/
    Dactro.<Service>.UnitTests/ AWS replaced by test doubles; mirrors src/Dactro.<Service>/
    Shared/                     helpers for unit tests only
  IntegrationTests/
    Dactro.<Service>.IntegrationTests/  runs against the AWS Emulator; one file per client area
    Shared/                     the emulator connection, for integration tests only
```

## Names

- Follow the [.NET naming guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/naming-guidelines).
- Clients end in `Client`, settings in `Options` and exceptions in `Exception`. An interface and its class differ only by the `I`.
- Methods are verbs, and methods that return a `Task` end in `Async`. Lists from AWS are streamed with `IAsyncEnumerable<T>`.
- Do not reuse a type name of the AWS SDK.
- Every public type and member has XML comments.

## Integration tests

Integration tests run against [AWS Emulator](https://aws.amazon.com/products/developer-tools/emulator/), the local
emulator AWS publishes. `./scripts/test.sh` starts one emulator before the run and stops it afterwards, so every test
shares it. Each test class works in a bucket or table of its own, so tests never see each other's data. The emulator runs in
Docker; its image is built once from `scripts/emulator/Dockerfile`, which installs the AWS package only when its
signature matches the AWS Emulator key. Requests are signed with the emulator's own keys and TLS trusts only its own
certificate. The emulator does not check IAM policies, so permissions are not tested there.
