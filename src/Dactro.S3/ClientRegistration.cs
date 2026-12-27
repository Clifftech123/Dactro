using Amazon.S3;

namespace Dactro;

public static class S3ClientRegistration
{
    /// <summary>Register the native S3 client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddS3(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonS3>(_ => new AmazonS3Client());
}
