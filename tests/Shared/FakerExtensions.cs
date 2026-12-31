using Bogus;

namespace Dactro.Testing;

/// <summary>
/// Synthetic AWS names for tests. Nothing here is a real AWS resource.
/// </summary>
internal static class FakerExtensions
{
    /// <summary>Creates a <see cref="Faker"/> that gives the same values on every run.</summary>
    internal static Faker Seeded(int seed) => new() { Random = new Randomizer(seed) };

    /// <summary>Gets a valid, unique-looking S3 bucket name: lowercase letters and digits, 3 to 63 characters.</summary>
    internal static string BucketName(this Faker faker) =>
        $"dactro-test-{faker.Random.AlphaNumeric(12).ToLowerInvariant()}";

    /// <summary>Gets an S3 object key in a folder, such as <c>a1b2c3/report.pdf</c>.</summary>
    internal static string Key(this Faker faker) =>
        $"{faker.Random.AlphaNumeric(6).ToLowerInvariant()}/{faker.System.FileName()}";
}
