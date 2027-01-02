using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

/// <summary>
/// Puts every test of this project on the same <see cref="AwsEmulator"/>.
/// </summary>
[CollectionDefinition(Name)]
public sealed class AwsEmulatorCollection : ICollectionFixture<AwsEmulator>
{
    public const string Name = "AWS Emulator";
}
