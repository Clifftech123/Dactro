# Dactro.S3

Amazon S3 for .NET applications. `IS3StorageClient` uploads, downloads, copies, moves, lists and deletes objects, reads their properties, restores archived objects and creates presigned URLs. It checks the limits in the Amazon S3 documentation before a request is sent, and turns AWS errors into `AwsServiceException`.

## Install

```sh
dotnet add package Dactro.S3
```

## Register

```csharp
builder.Services.AddDactro(builder.Configuration).AddS3();
```

This registers `IS3StorageClient`, and the AWS SDK's `IAmazonS3` for anything the client does not cover. A client you register first is kept.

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
            cancellationToken);
}
```

The [S3 guide](https://github.com/Clifftech123/Dactro/blob/main/docs/s3.md) covers every operation, its options, limits and IAM permissions.
