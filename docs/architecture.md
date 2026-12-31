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

The S3 adapter uses a singleton SDK client and typed wrapper. A client registered before AddS3 takes precedence. The default constructor delegates to the [AWS SDK v4 credential chain](https://docs.aws.amazon.com/sdk-for-net/v4/developer-guide/creds-assign.html). No keys belong in typed resource options. Direct SDK access is available through IAmazonS3.

## Upload contract

- Give the workload only the permissions it needs. For basic writes scope s3:PutObject to the designated prefix. Review additional permissions for encryption, tagging or other features separately.
- The wrapper passes the key, stream and cancellation token into [PutObjectAsync](https://docs.aws.amazon.com/sdkfornet/v4/apidocs/items/S3/MS3PutObjectAsyncPutObjectRequestCancellationToken.html). It disables automatic closing and rewinding on the [request](https://docs.aws.amazon.com/sdkfornet/v4/apidocs/items/S3/TPutObjectRequest.html). Prefer a seekable stream until other inputs are verified with the SDK.
- Existing keys may be overwritten. Use unique application-generated keys or appropriate native conditional requests when replacement is unacceptable. Authorize keys independently of bucket configuration.
- The SDK owns retries. Cancellation before dispatch prevents a request. Cancellation or transport failure after dispatch cannot establish whether the service committed the write. Reconcile ambiguous outcomes before repeating a non-idempotent operation.
- The S3Upload sample checks request construction. It does not exercise HTTP, signing, IAM, retry behavior, emulators or data transfer.

## Boundaries for future work

The application selects modules. Each runtime module depends on Core as needed. The Dactro metapackage references runtime modules only. Testing, CLI and dashboard stay outside production dependencies. No universal cloud interface or alternative provider is planned.

For local tooling, require an explicit resource declaration and a verified local endpoint for each supported operation. Fail closed if prerequisites are missing. Keep production credentials out of emulator processes. Never fall back to a real account. Treat configuration as data. Require explicit consent before running application commands.

Bind any local dashboard to loopback by default. Separate emulator resources from application processes. Use [OpenTelemetry .NET](https://opentelemetry.io/docs/languages/dotnet/) with opt-in exporters. Omit credentials, authorization headers, presigned URLs, tokens, object bodies, item values and queue payloads from default telemetry.

## Folder layout

One package for each AWS service. Each package has one test project.

```text
src/Dactro.<Service>/
  I<Service><What>Client.cs     the whole public API, in one place
  <Service><What>Client.cs      the client; larger ones add one file per area
  Configuration/                Add...() and settings
  Models/                       data users pass in and get back
  Internal/                     helpers users never see, one job each
  README.md
tests/Dactro.<Service>.Tests/
  Unit/
tests/Shared/                   test code shared by the projects
```

## Names

- Follow the [.NET naming guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/naming-guidelines).
- Clients end in `Client`, settings in `Options` and exceptions in `Exception`. An interface and its class differ only by the `I`.
- Methods are verbs, and methods that return a `Task` end in `Async`. Lists from AWS are streamed with `IAsyncEnumerable<T>`.
- Do not reuse a type name of the AWS SDK.
- Every public type and member has XML comments.
