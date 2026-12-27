using Amazon.SimpleSystemsManagement;

namespace Dactro;

public static class ParameterStoreClientRegistration
{
    /// <summary>Register the native ParameterStore client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddParameterStore(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleSystemsManagement>(_ => new AmazonSimpleSystemsManagementClient());
}
