using Amazon.Lambda;

namespace Dactro;

public static class LambdaClientRegistration
{
    /// <summary>Register the native Lambda client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddLambda(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonLambda>(_ => new AmazonLambdaClient());
}
