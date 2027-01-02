namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<DynamoDBContributorInsights> GetContributorInsightsAsync(string tableName,
        string? indexName = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new DescribeContributorInsightsRequest { TableName = tableName, IndexName = indexName };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeContributorInsightsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return DynamoDBContributorInsightsMapper.ToDynamoDBContributorInsights(response);
    }

    /// <inheritdoc />
    public async Task<ContributorInsightsStatus> SetContributorInsightsAsync(string tableName, bool enabled,
        string? indexName = null, ContributorInsightsMode? mode = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UpdateContributorInsightsRequest
        {
            TableName = tableName,
            IndexName = indexName,
            ContributorInsightsAction = enabled ? ContributorInsightsAction.ENABLE : ContributorInsightsAction.DISABLE,
            ContributorInsightsMode = mode,
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateContributorInsightsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.ContributorInsightsStatus;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ContributorInsightsSummary> GetContributorInsightsSummariesAsync(string? tableName = null,
        CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListContributorInsightsAsync(
                new ListContributorInsightsRequest { TableName = tableName, NextToken = token }, cancel),
            page => page.ContributorInsightsSummaries, page => page.NextToken, cancellationToken);
}
