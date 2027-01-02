namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Reads what a batch <see cref="WriteRequest"/> writes.
/// </summary>
internal static class WriteRequestExtensions
{
    // The item of a put, or the key of a delete, as the caller gave it, so unprocessed requests can be returned.
    internal static Dictionary<string, AttributeValue> GetItemOrKey(this WriteRequest request) =>
        request.PutRequest?.Item ?? request.DeleteRequest.Key;
}
