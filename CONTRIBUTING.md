# Contributing

Read the [architecture](docs/architecture.md) and propose a focused AWS use case. Include cancellation, permissions, retries and service-specific failure behavior. Keep provisioning out of runtime calls and use synthetic inputs. Never include credentials or customer data in issues, fixtures or logs.

You need the .NET 11 SDK, and the .NET 10 runtime because the tests run on both.

```sh
./scripts/test.sh
```

The build workflow also checks the format, runs the samples and packs:

```sh
dotnet restore --locked-mode -p:NuGetAuditMode=all
dotnet format whitespace --no-restore --verify-no-changes
dotnet build -c Release --no-restore
dotnet run --project samples/Offline -c Release --no-build
dotnet pack -c Release --no-build -o artifacts
```

Tests and the sample use a mock SDK client. No live account is required. Review transitive packages with `dotnet list package --vulnerable --include-transitive`. Include updated lockfiles and notices with dependency changes. Contributions use the MIT license.
