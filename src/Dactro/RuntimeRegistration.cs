namespace Dactro;

/// <summary>Registers every Dactro service.</summary>
public static class RuntimeRegistration
{
    /// <summary>Registers every service. Each client is created on first use.</summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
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
