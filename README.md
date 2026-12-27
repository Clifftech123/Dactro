# Dactro — .NET Community Toolkit for AWS

Register AWS services in .NET with one builder. Use the full toolkit or install individual integrations, bind typed configuration and inject the official AWS SDK clients directly.

[![Build and test](https://github.com/Clifftech123/Dactro/actions/workflows/build.yml/badge.svg)](https://github.com/Clifftech123/Dactro/actions/workflows/build.yml) · [MIT](LICENSE) · .NET 10 · AWS SDK for .NET v4

[dotnet](https://github.com/topics/dotnet) · [csharp](https://github.com/topics/csharp) · [aws](https://github.com/topics/aws) · [aws-sdk](https://github.com/topics/aws-sdk) · [nuget](https://github.com/topics/nuget) · [dependency-injection](https://github.com/topics/dependency-injection)

[Architecture](docs/architecture.md) · [Roadmap](docs/roadmap.md) · [Contribute](CONTRIBUTING.md) · [Security](SECURITY.md)

## Register services

With the full Dactro package, register the ten bundled services in a .NET host.

```csharp
using Dactro;

builder.Services.AddDactro(builder.Configuration).AddAllAwsServices();
```

Or choose only what your application uses.

```csharp
builder.Services.AddDactro(builder.Configuration)
    .AddDynamoDB()
    .AddSQS()
    .AddEventBridge();
```

Clients are singletons created on demand. Register your own client before Dactro to customize its configuration. For additional AWS SDK services, reference the relevant official package and use `AddAwsClient<TClient>(factory)` from Dactro.Core.

## Included packages

| NuGet package | Registration | Injectable AWS client |
| --- | --- | --- |
| Dactro.S3 | `AddS3()` | `IAmazonS3` |
| Dactro.DynamoDB | `AddDynamoDB()` | `IAmazonDynamoDB` |
| Dactro.SQS | `AddSQS()` | `IAmazonSQS` |
| Dactro.SNS | `AddSNS()` | `IAmazonSimpleNotificationService` |
| Dactro.EventBridge | `AddEventBridge()` | `IAmazonEventBridge` |
| Dactro.Cognito | `AddCognito()` | `IAmazonCognitoIdentityProvider` |
| Dactro.SES | `AddSES()` | `IAmazonSimpleEmailServiceV2` |
| Dactro.SecretsManager | `AddSecretsManager()` | `IAmazonSecretsManager` |
| Dactro.ParameterStore | `AddParameterStore()` | `IAmazonSimpleSystemsManagement` |
| Dactro.Lambda | `AddLambda()` | `IAmazonLambda` |

Each module exposes the native client and its operations. Cognito covers user pools, SES uses the v2 API and Parameter Store uses the Systems Manager client. Dactro.S3 additionally provides a [typed upload helper](samples/S3Upload/Program.cs). Higher-level helpers for other services are on the roadmap.

## Install from a local NuGet feed

The packages are built from this repository. No version has been published to NuGet.org yet. From the trusted checkout, run the following commands with the .NET 10 SDK. Restoring external dependencies requires NuGet access or a populated cache.

```sh
dotnet restore --locked-mode
dotnet pack -c Release --no-restore -o artifacts
dotnet run --project samples/Offline --no-restore
```

Add the absolute path to the artifacts directory as a local NuGet source alongside nuget.org. From your application directory, choose the full package or individual modules.

```sh
dotnet add package Dactro --version 0.1.0-alpha.1
```

```sh
dotnet add package Dactro.DynamoDB --version 0.1.0-alpha.1
dotnet add package Dactro.SQS --version 0.1.0-alpha.1
```

## AWS access

The [offline sample](samples/Offline/Program.cs) uses test doubles and requires no account. Normal SDK clients use AWS region and credential resolution. Live requests can incur charges. Restrict workload roles to the required resources, keep credentials out of configuration files and provision resources separately.

Dactro has no mandatory backend or subscription. Local orchestration, a dashboard and Lambda host helpers are planned separately from client registration.

An independent community project by [Isaiah Clifford Opoku](https://github.com/Clifftech123), unaffiliated with AWS.
