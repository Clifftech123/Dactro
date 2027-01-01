# Dactro.S3

Amazon S3 for .NET applications, without calling the AWS SDK yourself.

- `IS3StorageClient` works with objects: uploads and downloads of any size, in parallel parts; directory transfers;
  copies, moves and renames; listings and versions; tags, ACLs, Object Lock, annotations and restores; presigned URLs,
  presigned browser forms and step-by-step multipart uploads.
- `IS3BucketClient` works with buckets: create, list and delete them, and read or change every setting, from
  versioning, policy, CORS and lifecycle to replication, notifications, inventory reports and S3 Metadata.

Both check the limits in the Amazon S3 documentation before a request is sent, and turn AWS errors into
`AwsServiceException`.

## Install

```sh
dotnet add package Dactro.S3
```

## Register

```csharp
builder.Services.AddDactro(builder.Configuration).AddS3();
```

This registers `IS3StorageClient`, `IS3BucketClient` and the AWS SDK's `IAmazonS3`. A client you register first is kept.

## Use

```csharp
public sealed class Invoices(IS3StorageClient storage)
{
    public async Task SaveAsync(string id, Stream pdf, CancellationToken cancellationToken)
    {
        var options = new S3UploadOptions { ContentType = "application/pdf", Overwrite = false };
        options.Metadata["customer"] = "c-1042";
        await storage.UploadAsync("contoso-invoices", $"2026/{id}.pdf", pdf, options, cancellationToken);
    }

    public Task<Uri> ShareAsync(string id, CancellationToken cancellationToken) =>
        storage.GenerateDownloadUrlAsync("contoso-invoices", $"2026/{id}.pdf", TimeSpan.FromHours(1),
            cancellationToken: cancellationToken);
}
```

```csharp
public sealed class Setup(IS3BucketClient buckets)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await buckets.CreateIfNotExistsAsync("contoso-invoices", cancellationToken: cancellationToken);
        await buckets.SetVersioningAsync("contoso-invoices",
            new S3BucketVersioningConfig { Status = VersionStatus.Enabled }, cancellationToken: cancellationToken);
    }
}
```

The [S3 guide](https://github.com/Clifftech123/Dactro/blob/main/docs/s3.md) covers every operation, its options, limits and IAM permissions, and the few S3 operations left out and why.
