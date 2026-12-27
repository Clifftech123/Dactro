using Amazon.SimpleEmailV2;

namespace Dactro;

public static class SESClientRegistration
{
    /// <summary>Register the native SES client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddSES(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleEmailServiceV2>(_ => new AmazonSimpleEmailServiceV2Client());
}
