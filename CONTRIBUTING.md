# Contributing

Read the [architecture](docs/architecture.md) and propose a focused AWS use case. Include cancellation, permissions, retries and service-specific failure behavior. Keep provisioning out of runtime calls and use synthetic inputs. Never include credentials or customer data in issues, fixtures or logs.

You need the .NET 11 SDK, the .NET 10 runtime because the tests run on both, and Docker for the integration tests.

```sh
./scripts/test.sh
```

The build workflow also checks the format, runs the samples and packs:

```sh
dotnet restore --locked-mode -p:NuGetAuditMode=all
dotnet format whitespace --no-restore --verify-no-changes
dotnet build -c Release --no-restore
dotnet run --project samples/Offline -c Release --no-build
dotnet run --project samples/S3Upload -c Release --no-build
dotnet pack -c Release --no-build -o artifacts
```

Unit tests and the samples use a mock SDK client. Integration tests run against [AWS Emulator](https://aws.amazon.com/products/developer-tools/emulator/) on your machine, which `./scripts/test.sh` starts and stops. No AWS account is used. Review transitive packages with `dotnet list package --vulnerable --include-transitive`. Include updated lockfiles and notices with dependency changes. Contributions use the MIT license.
