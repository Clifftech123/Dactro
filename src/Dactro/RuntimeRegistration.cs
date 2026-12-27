namespace Dactro;

public static class RuntimeRegistration
{
    /// <summary>Register all bundled AWS clients. Clients are created only when resolved.</summary>
    public static DactroBuilder AddAllAwsServices(this DactroBuilder builder) =>
        builder
            .AddS3()
            .AddDynamoDB()
            .AddSQS()
            .AddSNS()
            .AddEventBridge()
            .AddCognito()
            .AddSES()
            .AddSecretsManager()
            .AddParameterStore()
            .AddLambda();
}
