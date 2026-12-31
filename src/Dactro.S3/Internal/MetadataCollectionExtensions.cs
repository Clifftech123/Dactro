namespace Dactro.S3.Internal;

/// <summary>
/// Converts the user-defined metadata of the AWS SDK.
/// </summary>
internal static class MetadataCollectionExtensions
{
    private const string Prefix = "x-amz-meta-";

    // The SDK keeps the x-amz-meta- prefix on names; users set and read them without it.
    internal static IReadOnlyDictionary<string, string> ToReadOnlyDictionary(this MetadataCollection metadata) =>
        metadata.Keys.ToDictionary(
            name => name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? name[Prefix.Length..] : name,
            name => metadata[name],
            StringComparer.OrdinalIgnoreCase);

    internal static void AddRange(this MetadataCollection metadata, IDictionary<string, string> values)
    {
        foreach (var (name, value) in values)
            metadata.Add(name, value);
    }
}
