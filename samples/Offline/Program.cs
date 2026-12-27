using System.ComponentModel.DataAnnotations;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro;
using Dactro.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

var builder = Host.CreateEmptyApplicationBuilder(null);
builder.Configuration["Storage:DocumentsBucket"] = "offline-documents";
var fake = new Mock<IAmazonS3>(MockBehavior.Strict);
fake.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new PutObjectResponse());
fake.Setup(s => s.Dispose());
builder.Services.AddSingleton<IAmazonS3>(fake.Object);
builder.Services.AddDactro(builder.Configuration).AddS3<StorageOptions>("Storage");
using var host = builder.Build();
var storage = host.Services.GetRequiredService<IS3Storage<StorageOptions>>();
using var content = new MemoryStream("Hello Dactro"u8.ToArray());
await storage.Bucket(x => x.DocumentsBucket).UploadAsync("hello.txt", content, CancellationToken.None);
fake.Verify(s => s.PutObjectAsync(It.Is<PutObjectRequest>(r =>
    r.BucketName == "offline-documents" && r.Key == "hello.txt"), CancellationToken.None), Times.Once);
Console.WriteLine("Offline S3 request verified. No object was sent to AWS.");

public sealed class StorageOptions
{
    [Required] public string DocumentsBucket { get; set; } = "";
}
