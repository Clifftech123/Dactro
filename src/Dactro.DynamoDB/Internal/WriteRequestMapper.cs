namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="WriteRequest"/> for one put or delete in a batch.
/// </summary>
internal static class WriteRequestMapper
{
    internal static WriteRequest ToPutWriteRequest(IDictionary<string, AttributeValue> item) =>
        new() { PutRequest = new PutRequest { Item = item.ToAttributeMap() } };

    internal static WriteRequest ToDeleteWriteRequest(IDictionary<string, AttributeValue> key) =>
        new() { DeleteRequest = new DeleteRequest { Key = key.ToAttributeMap() } };
}
