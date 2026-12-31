using Amazon.S3;
using Amazon.S3.Model;
using Dactro;
using Dactro.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

// Uploads a file through IS3StorageClient, with the AWS SDK client replaced by a test double, so nothing reaches AWS.
var builder = Host.CreateEmptyApplicationBuilder(null);
builder.Configuration["Storage:DocumentsBucket"] = "offline-documents";
var fake = new Mock<IAmazonS3>(MockBehavior.Strict);
fake.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new PutObjectResponse { ETag = "\"offline\"" });
fake.Setup(s => s.Dispose());
builder.Services.AddSingleton<IAmazonS3>(fake.Object);
builder.Services.AddDactro(builder.Configuration).AddS3();
using var host = builder.Build();

var storage = host.Services.GetRequiredService<IS3StorageClient>();
var bucket = builder.Configuration["Storage:DocumentsBucket"]!;
using var content = new MemoryStream("Hello Dactro"u8.ToArray());
var uploaded = await storage.UploadAsync(bucket, "hello.txt", content, new S3UploadOptions
{
    ContentType = "text/plain",
    Overwrite = false,
});

fake.Verify(s => s.PutObjectAsync(It.Is<PutObjectRequest>(r =>
    r.BucketName == "offline-documents" && r.Key == "hello.txt" && r.IfNoneMatch == "*"),
    CancellationToken.None), Times.Once);
Console.WriteLine($"Offline S3 upload verified (ETag {uploaded.ETag}). No object was sent to AWS.");
