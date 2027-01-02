namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Copies dictionaries into the form the AWS SDK requests take.
/// </summary>
internal static class DictionaryExtensions
{
    // A copy, so a dictionary the caller changes after the call cannot change a request that is being retried.
    internal static Dictionary<string, AttributeValue> ToAttributeMap(
        this IDictionary<string, AttributeValue> values) => new(values);

    // DynamoDB rejects an empty ExpressionAttributeNames or ExpressionAttributeValues, so an empty one is not sent.
    internal static Dictionary<TKey, TValue>? NullIfEmpty<TKey, TValue>(this Dictionary<TKey, TValue>? values)
        where TKey : notnull =>
        values is { Count: > 0 } ? new Dictionary<TKey, TValue>(values) : null;
}
