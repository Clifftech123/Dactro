namespace Dactro.DynamoDB;

/// <summary>
/// The CloudWatch Contributor Insights settings of a table or index, from
/// <see cref="IDynamoDBTableClient.GetContributorInsightsAsync"/>.
/// </summary>
/// <param name="TableName">
/// The name of the table.
/// </param>
/// <param name="IndexName">
/// The name of the index, or <c>null</c> for the table itself.
/// </param>
/// <param name="Status">
/// Whether Contributor Insights is on, such as <c>ENABLED</c> or <c>DISABLED</c>.
/// </param>
/// <param name="Mode">
/// What it tracks: every access, or only throttled keys.
/// </param>
/// <param name="RuleNames">
/// The names of the Contributor Insights rules for the table or index.
/// </param>
/// <param name="LastUpdated">
/// When the settings last changed.
/// </param>
/// <param name="FailureMessage">
/// Why the last change failed, or <c>null</c>.
/// </param>
public sealed record DynamoDBContributorInsights(string TableName, string? IndexName,
    ContributorInsightsStatus? Status, ContributorInsightsMode? Mode, IReadOnlyList<string> RuleNames,
    DateTimeOffset? LastUpdated, string? FailureMessage);
