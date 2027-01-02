# Dactro engineering roadmap

Independent MIT project • AWS only • no mandatory backend or subscription

## Package catalog

The full package, Core and ten AWS modules build locally. The table describes service goals beyond SDK registration. Testing and CLI packages remain planned. A public NuGet flat-container lookup on 27 December 2026 returned no version index for these 14 names. Recheck ownership, reservation and publishing permissions before release.

| Package | First useful contract |
| --- | --- |
| Dactro.Core | Implemented typed configuration, validation and registration |
| Dactro.S3 | Implemented upload. Next add download, delete, paginated listing and expiring presigned URLs |
| Dactro | Runtime metapackage that excludes development tools |
| Dactro.DynamoDB | Implemented: the whole DynamoDB API except the legacy global tables operations and `DescribeEndpoints`. Items (CRUD, conditions, queries, scans, batches, transactions, PartiQL, vector search) and tables (time to live, backups, point-in-time recovery, exports, imports, bulk loads, Kinesis streaming, Contributor Insights, tags, resource policies, replica auto scaling) |
| Dactro.SQS | Send, receive, delete, visibility and partial batch failures |
| Dactro.SNS | Publish messages and attributes |
| Dactro.EventBridge | Publish events and expose failed entries individually |
| Dactro.Cognito | User and token workflows with native SDK access |
| Dactro.SES | Email and templates |
| Dactro.SecretsManager | Secret retrieval with optional bounded expiry and rotation tests |
| Dactro.ParameterStore | Typed parameter retrieval and configuration |
| Dactro.Lambda | Host integration and event helpers alongside existing AWS tooling |
| Dactro.Testing | Reusable fixtures with isolated local resources |
| Dactro.Cli | Separately installed .NET tool for local development |

## Delivery order

1. **Foundation.** Keep runtime dependencies small, options validated and native clients injectable. Demonstrate the same storage contract from console, ASP.NET Core, a worker and Lambda. Offline console samples cover multiple registrations and the typed S3 helper.
2. **Service slices.** Complete S3, then DynamoDB and SQS. For each operation test cancellation, pagination where relevant, partial responses, retry boundaries, permissions and idempotency. Add provider integration fixtures only after qualifying a local backend.
3. **Local development.** Implement `dactro init`, `dactro dev`, `dactro dashboard` and `dactro stop`. Check Docker readiness, platform compatibility, licenses, costs and service coverage per operation. Start only declared services and clean up only owned resources. Evaluate [AWS SAM local](https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/using-sam-cli-local.html) for Lambda. Maintain an explicit unsupported state.
4. **Dashboard.** Show process status, dependency graph, logs, traces and metrics. Add S3 browsing and DynamoDB inspection with deliberate access controls. Require explicit confirmation before receiving SQS messages because inspection can change visibility and receive counts.
5. **Service expansion.** Add modules in response to concrete examples. Compare [Powertools for AWS Lambda (.NET)](https://docs.powertools.aws.dev/lambda/dotnet/) before designing overlapping helpers. Consider Step Functions, Bedrock, KMS, CloudWatch and API Gateway later.
6. **Preview.** Test a clean consumer from packed artifacts. Verify metadata, dependency licenses, public API compatibility, documentation and release provenance. Publish only with explicit maintainer approval.

## Release evidence

- [x] Credential-free sample and unit and host integration tests.
- [x] Locked dependencies, formatting, build, test and pack workflow for Windows, Linux and macOS.
- [ ] Record supported SDK and service combinations, emulator versions, licenses and known limitations.
- [ ] Validate live behavior separately in an explicitly authorized disposable AWS environment with a dedicated role, account and region checks, cost controls and verified teardown. Keep live tests disabled in ordinary CI.
- [ ] Document per-operation IAM policy, failure semantics and upgrade guidance. Verify fresh consumer installs and API compatibility before public release.
