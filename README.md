# Dactro

An independent .NET community toolkit for AWS. Bind resource names once at startup, inject a typed service and keep native AWS SDK access for advanced operations.

[![Build and test](https://github.com/Clifftech123/Dactro/actions/workflows/build.yml/badge.svg)](https://github.com/Clifftech123/Dactro/actions/workflows/build.yml) · [MIT](LICENSE) · .NET 10 · Experimental

[dotnet](https://github.com/topics/dotnet) · [csharp](https://github.com/topics/csharp) · [aws](https://github.com/topics/aws) · [amazon-s3](https://github.com/topics/amazon-s3) · [dependency-injection](https://github.com/topics/dependency-injection)

[Roadmap](docs/roadmap.md) · [Architecture](docs/architecture.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

## Try it without an AWS account

The prototype supports typed configuration and one S3 operation, upload. The [offline example](samples/Offline/Program.cs) injects a strict fake AWS client and verifies the outgoing request. It needs no credentials, Docker, bucket or running service. The initial package restore needs NuGet access or a populated cache.

```sh
git clone https://github.com/Clifftech123/Dactro.git
cd Dactro
dotnet restore --locked-mode
dotnet run --project samples/Offline --no-restore
```

Expected output

```text
Offline S3 request verified. No object was sent to AWS.
```

## Use the prototype in an application

No packages have been published. Reference [Dactro.S3](src/Dactro.S3/Dactro.S3.csproj) from source. It brings in [Dactro.Core](src/Dactro.Core/Dactro.Core.csproj). Use a .NET host with configuration enabled and set the environment-specific bucket through `Storage__DocumentsBucket`.

**Live AWS example.** Without a pre-registered client the SDK uses its normal region and credential resolution. Calling UploadAsync can incur charges and replace an existing object. Use a dedicated test bucket with restricted write access. Dactro never provisions the bucket.

```csharp
using System.ComponentModel.DataAnnotations;
using Dactro;
using Dactro.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDactro(builder.Configuration)
    .AddS3<StorageOptions>("Storage");
builder.Services.AddTransient<DocumentWriter>();
using var host = builder.Build();
await host.RunAsync();

public sealed class StorageOptions
{
    [Required] public string DocumentsBucket { get; set; } = "";
}

public sealed class DocumentWriter(IS3Storage<StorageOptions> storage)
{
    public Task SaveAsync(string key, Stream stream, CancellationToken cancellationToken) =>
        storage.Bucket(x => x.DocumentsBucket).UploadAsync(key, stream, cancellationToken);
}
```

The registration example starts a host. An application handler must call SaveAsync. The caller owns the readable stream and keeps it open until the task completes. The wrapper asks the SDK to use the current stream position. Direct callers receive the native PutObjectResponse. SDK failures propagate to the caller.

Inject `IAmazonS3` for other operations. Register your own client before AddS3 for custom behavior. Keep resource selection in trusted application code. Never accept an arbitrary bucket selector from a request.

## Scope

AWS is the sole provider. DynamoDB, SQS, the CLI, dashboard, Lambda helpers and observability integrations are planned. The toolkit has no hosted service or subscription. Normal AWS service charges still apply.

Created by [Isaiah Clifford Opoku](https://github.com/Clifftech123). Independent community project, unaffiliated with AWS.
