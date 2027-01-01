namespace Dactro.S3.Internal;

/// <summary>
/// Converts the AWS SDK's list of <see cref="Tag"/> into a dictionary.
/// </summary>
internal static class TagListExtensions
{
    internal static IReadOnlyDictionary<string, string> ToReadOnlyDictionary(this IEnumerable<Tag> tags) =>
        tags.ToDictionary(tag => tag.Key, tag => tag.Value ?? "", StringComparer.Ordinal);
}
