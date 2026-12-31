namespace Dactro.S3.Internal;

/// <summary>
/// Converts dictionaries of tags into the AWS SDK's <see cref="Tag"/> list.
/// </summary>
internal static class DictionaryExtensions
{
    internal static List<Tag> ToTagSet(this IDictionary<string, string> tags) =>
        tags.Select(tag => new Tag { Key = tag.Key, Value = tag.Value }).ToList();
}
