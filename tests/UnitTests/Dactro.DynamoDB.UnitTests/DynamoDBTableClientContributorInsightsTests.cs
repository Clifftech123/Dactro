using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientContributorInsightsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4105);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientContributorInsightsTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task GetContributorInsightsAsync_Index_ReturnsItsSettings()
    {
        var table = _faker.TableName();
        _sdk.Setup(s => s.DescribeContributorInsightsAsync(
                It.Is<DescribeContributorInsightsRequest>(r => r.TableName == table && r.IndexName == "by-status"),
                CancellationToken.None))
            .ReturnsAsync(new DescribeContributorInsightsResponse
            {
                TableName = table,
                IndexName = "by-status",
                ContributorInsightsStatus = ContributorInsightsStatus.ENABLED,
                ContributorInsightsMode = ContributorInsightsMode.THROTTLED_KEYS,
                ContributorInsightsRuleList = ["DynamoDBContributorInsights-PKC-orders"],
                LastUpdateDateTime = new DateTime(2027, 1, 2, 9, 30, 0, DateTimeKind.Unspecified),
                FailureException = new FailureException { ExceptionDescription = "Rule limit reached" },
            });

        var insights = await _client.GetContributorInsightsAsync(table, "by-status");

        Assert.Equal(table, insights.TableName);
        Assert.Equal("by-status", insights.IndexName);
        Assert.Equal(ContributorInsightsStatus.ENABLED, insights.Status);
        Assert.Equal(ContributorInsightsMode.THROTTLED_KEYS, insights.Mode);
        Assert.Equal(["DynamoDBContributorInsights-PKC-orders"], insights.RuleNames);
        Assert.Equal(new DateTimeOffset(2027, 1, 2, 9, 30, 0, TimeSpan.Zero), insights.LastUpdated);
        Assert.Equal("Rule limit reached", insights.FailureMessage);
    }

    [Fact]
    public async Task GetContributorInsightsAsync_NeverSet_ReturnsEmptyRulesAndNoTimes()
    {
        _sdk.Setup(s => s.DescribeContributorInsightsAsync(It.IsAny<DescribeContributorInsightsRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new DescribeContributorInsightsResponse
            {
                ContributorInsightsStatus = ContributorInsightsStatus.DISABLED,
            });

        var insights = await _client.GetContributorInsightsAsync(_faker.TableName());

        Assert.Empty(insights.RuleNames);
        Assert.Null(insights.LastUpdated);
        Assert.Null(insights.FailureMessage);
    }

    [Theory]
    [InlineData(true, "ENABLE")]
    [InlineData(false, "DISABLE")]
    public async Task SetContributorInsightsAsync_State_SendsTheAction(bool enabled, string action)
    {
        UpdateContributorInsightsRequest? sent = null;
        _sdk.Setup(s => s.UpdateContributorInsightsAsync(It.IsAny<UpdateContributorInsightsRequest>(),
                CancellationToken.None))
            .Callback((UpdateContributorInsightsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new UpdateContributorInsightsResponse
            {
                ContributorInsightsStatus = ContributorInsightsStatus.ENABLING,
            });

        var status = await _client.SetContributorInsightsAsync(_faker.TableName(), enabled, "by-status",
            ContributorInsightsMode.ACCESSED_AND_THROTTLED_KEYS);

        Assert.Equal(ContributorInsightsStatus.ENABLING, status);
        Assert.Equal(action, sent!.ContributorInsightsAction.Value);
        Assert.Equal("by-status", sent.IndexName);
        Assert.Equal(ContributorInsightsMode.ACCESSED_AND_THROTTLED_KEYS, sent.ContributorInsightsMode);
    }

    [Fact]
    public async Task SetContributorInsightsAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.UpdateContributorInsightsAsync(It.IsAny<UpdateContributorInsightsRequest>(),
                CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ResourceNotFoundException"));

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.SetContributorInsightsAsync(_faker.TableName(), true));
    }

    [Fact]
    public async Task GetContributorInsightsSummariesAsync_TwoPages_StreamsEverySummary()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListContributorInsightsAsync(It.IsAny<ListContributorInsightsRequest>(),
                CancellationToken.None))
            .ReturnsAsync((ListContributorInsightsRequest request, CancellationToken _) =>
            {
                tokens.Add(request.NextToken);
                return tokens.Count == 1
                    ? new ListContributorInsightsResponse
                    {
                        ContributorInsightsSummaries = [new ContributorInsightsSummary()],
                        NextToken = "next",
                    }
                    : new ListContributorInsightsResponse
                    {
                        ContributorInsightsSummaries = [new ContributorInsightsSummary()],
                    };
            });

        Assert.Equal(2, (await _client.GetContributorInsightsSummariesAsync().ToListAsync()).Count);
        Assert.Equal([null, "next"], tokens);
    }

    [Fact]
    public async Task GetContributorInsightsAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetContributorInsightsAsync(""));
}
