# Contributing

Read the [architecture](docs/architecture.md) and propose a focused AWS use case. Include cancellation, permissions, retries and service-specific failure behavior. Keep provisioning out of runtime calls and use synthetic inputs. Never include credentials or customer data in issues, fixtures or logs.

Run the same checks as CI with the .NET 10 SDK selected by global.json.

```sh
dotnet restore --locked-mode -p:NuGetAuditMode=all
dotnet format whitespace --no-restore --verify-no-changes
dotnet build -c Release --no-restore -warnaserror
dotnet test -c Release --no-build
dotnet run --project samples/Offline -c Release --no-build
dotnet pack -c Release --no-build -o artifacts
```

Tests and the sample use a mock SDK client. No live account is required. Review transitive packages with `dotnet list package --vulnerable --include-transitive`. Include updated lockfiles and notices with dependency changes. Contributions use the MIT license.
