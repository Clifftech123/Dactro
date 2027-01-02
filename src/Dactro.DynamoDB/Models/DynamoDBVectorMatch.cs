namespace Dactro.DynamoDB;

/// <summary>
/// One item <see cref="IDynamoDBItemClient.SearchVectorsAsync"/> found near the search vector.
/// </summary>
/// <param name="Item">
/// The item's attributes.
/// </param>
/// <param name="Score">
/// How far the item is from the search vector, by the index's distance metric: for <c>COSINE</c> and
/// <c>EUCLIDEAN</c> a smaller score is nearer; for <c>DOT_PRODUCT</c> a higher score is nearer.
/// </param>
public sealed record DynamoDBVectorMatch(Dictionary<string, AttributeValue> Item, double? Score);
