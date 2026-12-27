using Amazon.SQS;

namespace Dactro;

public static class SQSClientRegistration
{
    /// <summary>Register the native SQS client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddSQS(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSQS>(_ => new AmazonSQSClient());
}
