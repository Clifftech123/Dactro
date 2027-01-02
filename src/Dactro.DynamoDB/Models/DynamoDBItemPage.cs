namespace Dactro.DynamoDB;

/// <summary>
/// One page of a query or scan, returned by <see cref="IDynamoDBItemClient.QueryPageAsync"/> and
/// <see cref="IDynamoDBItemClient.ScanPageAsync"/>.
/// </summary>
/// <param name="Items">
/// The items of this page. A page can be empty while more pages follow, when the filter left out every item read.
/// </param>
/// <param name="LastEvaluatedKey">
/// The key to continue from: pass it as the <c>ExclusiveStartKey</c> option to get the next page. It is <c>null</c>
/// after the last page. It can be set even when no more items follow.
/// </param>
/// <param name="Count">
/// The number of items that matched on this page, after any filter. With the <c>Select</c> option
/// <see cref="Select.COUNT"/>, this is set and <paramref name="Items"/> is empty.
/// </param>
/// <param name="ScannedCount">
/// The number of items read on this page, before any filter. It is what the page's read capacity was spent on.
/// </param>
public sealed record DynamoDBItemPage(IReadOnlyList<Dictionary<string, AttributeValue>> Items,
    Dictionary<string, AttributeValue>? LastEvaluatedKey, int Count, int ScannedCount);
