namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Maps the AWS SDK's <see cref="SearchResultItem"/> to a <see cref="DynamoDBVectorMatch"/>.
/// </summary>
internal static class DynamoDBVectorMatchMapper
{
    internal static DynamoDBVectorMatch ToDynamoDBVectorMatch(SearchResultItem result) =>
        new(result.Item ?? [], result.Score);
}
