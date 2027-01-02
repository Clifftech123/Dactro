using Amazon.S3;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests.Infrastructure;

/// <summary>
/// Creates Amazon S3 clients for the shared <see cref="AwsEmulator"/>.
/// </summary>
internal static class AwsEmulatorExtensions
{
    /// <summary>Creates an AWS SDK S3 client signed with the emulator's keys.</summary>
    internal static IAmazonS3 CreateS3Client(this AwsEmulator emulator) =>
        // The emulator takes the bucket in the path, never in the host name.
        new AmazonS3Client(emulator.Credentials, emulator.Configure(new AmazonS3Config { ForcePathStyle = true }));
}
