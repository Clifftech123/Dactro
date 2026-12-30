using Amazon.S3;
using Dactro.Tests;

namespace Dactro.S3.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonS3>(builder => builder.AddS3());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonS3>(builder => builder.AddS3());
}
