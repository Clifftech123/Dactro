using Amazon.SimpleSystemsManagement;

namespace Dactro;

/// <summary>Registers the Parameter Store client.</summary>
public static class ParameterStoreClientRegistration
{
    /// <summary>
    /// Registers the Parameter Store client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddParameterStore(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSimpleSystemsManagement>(_ => new AmazonSimpleSystemsManagementClient());
}
