namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Maps the AWS SDK's <see cref="DescribeContributorInsightsResponse"/> to <see cref="DynamoDBContributorInsights"/>.
/// </summary>
internal static class DynamoDBContributorInsightsMapper
{
    internal static DynamoDBContributorInsights ToDynamoDBContributorInsights(
        DescribeContributorInsightsResponse response) =>
        new(response.TableName, response.IndexName, response.ContributorInsightsStatus,
            response.ContributorInsightsMode, response.ContributorInsightsRuleList ?? [],
            response.LastUpdateDateTime.ToDateTimeOffset(), response.FailureException?.ExceptionDescription);
}
