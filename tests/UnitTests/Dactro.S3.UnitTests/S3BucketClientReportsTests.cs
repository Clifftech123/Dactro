using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3BucketClientReportsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(5353);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3BucketClient _client;

    public S3BucketClientReportsTests() => _client = new S3BucketClient(_sdk.Object);

    [Fact]
    public async Task SetAnalyticsConfigurationAsync_NoId_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetAnalyticsConfigurationAsync(_faker.BucketName(), new AnalyticsConfiguration()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetInventoryConfigurationAsync_Configuration_SendsItUnderItsId()
    {
        PutBucketInventoryConfigurationRequest? sent = null;
        _sdk.Setup(s => s.PutBucketInventoryConfigurationAsync(It.IsAny<PutBucketInventoryConfigurationRequest>(),
                CancellationToken.None))
            .Callback<PutBucketInventoryConfigurationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketInventoryConfigurationResponse());
        var configuration = new InventoryConfiguration { InventoryId = "daily" };

        await _client.SetInventoryConfigurationAsync(_faker.BucketName(), configuration);

        Assert.Equal("daily", sent!.InventoryId);
        Assert.Same(configuration, sent.InventoryConfiguration);
    }

    [Fact]
    public async Task GetMetricsConfigurationAsync_NoSuchConfiguration_ReturnsNull()
    {
        _sdk.Setup(s => s.GetBucketMetricsConfigurationAsync(It.IsAny<GetBucketMetricsConfigurationRequest>(),
                CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchConfiguration",
            });

        Assert.Null(await _client.GetMetricsConfigurationAsync(_faker.BucketName(), "missing"));
    }

    [Fact]
    public async Task DeleteIntelligentTieringConfigurationAsync_NoSuchConfiguration_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteBucketIntelligentTieringConfigurationAsync(
                It.IsAny<DeleteBucketIntelligentTieringConfigurationRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchConfiguration",
            });

        await _client.DeleteIntelligentTieringConfigurationAsync(_faker.BucketName(), "missing");
    }

    [Fact]
    public async Task DeleteMetricsConfigurationAsync_EmptyId_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.DeleteMetricsConfigurationAsync(_faker.BucketName(), " "));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAnalyticsConfigurationsAsync_Truncated_FollowsTheNextToken()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListBucketAnalyticsConfigurationsAsync(It.IsAny<ListBucketAnalyticsConfigurationsRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ListBucketAnalyticsConfigurationsRequest, CancellationToken>((request, _) =>
                tokens.Add(request.ContinuationToken))
            .ReturnsAsync(() => tokens.Count == 1
                ? new ListBucketAnalyticsConfigurationsResponse
                {
                    AnalyticsConfigurationList = [new AnalyticsConfiguration { AnalyticsId = "a" }],
                    IsTruncated = true,
                    NextContinuationToken = "next",
                }
                : new ListBucketAnalyticsConfigurationsResponse
                {
                    AnalyticsConfigurationList = [new AnalyticsConfiguration { AnalyticsId = "b" }],
                    IsTruncated = false,
                });

        var ids = await _client.GetAnalyticsConfigurationsAsync(_faker.BucketName()).Select(c => c.AnalyticsId)
            .ToListAsync();

        Assert.Equal([null, "next"], tokens);
        Assert.Equal(["a", "b"], ids);
    }

    [Fact]
    public async Task GetInventoryConfigurationsAsync_Truncated_FollowsTheNextToken()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListBucketInventoryConfigurationsAsync(It.IsAny<ListBucketInventoryConfigurationsRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ListBucketInventoryConfigurationsRequest, CancellationToken>((request, _) =>
                tokens.Add(request.ContinuationToken))
            .ReturnsAsync(() => tokens.Count == 1
                ? new ListBucketInventoryConfigurationsResponse
                {
                    InventoryConfigurationList = [new InventoryConfiguration { InventoryId = "a" }],
                    IsTruncated = true,
                    NextToken = "next",
                }
                : new ListBucketInventoryConfigurationsResponse { IsTruncated = false });

        var ids = await _client.GetInventoryConfigurationsAsync(_faker.BucketName()).Select(c => c.InventoryId)
            .ToListAsync();

        Assert.Equal([null, "next"], tokens);
        Assert.Equal(["a"], ids);
    }

    [Fact]
    public async Task GetMetricsConfigurationsAsync_Truncated_FollowsTheNextToken()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListBucketMetricsConfigurationsAsync(It.IsAny<ListBucketMetricsConfigurationsRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ListBucketMetricsConfigurationsRequest, CancellationToken>((request, _) =>
                tokens.Add(request.ContinuationToken))
            .ReturnsAsync(() => tokens.Count == 1
                ? new ListBucketMetricsConfigurationsResponse { IsTruncated = true, NextToken = "next" }
                : new ListBucketMetricsConfigurationsResponse
                {
                    MetricsConfigurationList = [new MetricsConfiguration { MetricsId = "m" }],
                    IsTruncated = false,
                });

        var ids = await _client.GetMetricsConfigurationsAsync(_faker.BucketName()).Select(c => c.MetricsId)
            .ToListAsync();

        Assert.Equal([null, "next"], tokens);
        Assert.Equal(["m"], ids);
    }

    [Fact]
    public async Task GetIntelligentTieringConfigurationsAsync_Truncated_FollowsTheNextToken()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListBucketIntelligentTieringConfigurationsAsync(
                It.IsAny<ListBucketIntelligentTieringConfigurationsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ListBucketIntelligentTieringConfigurationsRequest, CancellationToken>((request, _) =>
                tokens.Add(request.ContinuationToken))
            .ReturnsAsync(() => tokens.Count == 1
                ? new ListBucketIntelligentTieringConfigurationsResponse { IsTruncated = true, NextContinuationToken = "next" }
                : new ListBucketIntelligentTieringConfigurationsResponse
                {
                    IntelligentTieringConfigurationList = [new IntelligentTieringConfiguration { IntelligentTieringId = "t" }],
                    IsTruncated = false,
                });

        var ids = await _client.GetIntelligentTieringConfigurationsAsync(_faker.BucketName())
            .Select(c => c.IntelligentTieringId).ToListAsync();

        Assert.Equal([null, "next"], tokens);
        Assert.Equal(["t"], ids);
    }

    [Fact]
    public async Task CreateMetadataConfigurationAsync_NoJournalTable_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.CreateMetadataConfigurationAsync(_faker.BucketName(), new MetadataConfiguration()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateMetadataConfigurationAsync_JournalTable_SendsTheConfiguration()
    {
        CreateBucketMetadataConfigurationRequest? sent = null;
        _sdk.Setup(s => s.CreateBucketMetadataConfigurationAsync(It.IsAny<CreateBucketMetadataConfigurationRequest>(),
                CancellationToken.None))
            .Callback<CreateBucketMetadataConfigurationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CreateBucketMetadataConfigurationResponse());
        var configuration = new MetadataConfiguration { JournalTableConfiguration = new JournalTableConfiguration() };

        await _client.CreateMetadataConfigurationAsync(_faker.BucketName(), configuration);

        Assert.Same(configuration, sent!.MetadataConfiguration);
    }

    [Fact]
    public async Task GetMetadataConfigurationAsync_NotFound_ReturnsNull()
    {
        _sdk.Setup(s => s.GetBucketMetadataConfigurationAsync(It.IsAny<GetBucketMetadataConfigurationRequest>(),
                CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "MetadataConfigurationNotFound",
            });

        Assert.Null(await _client.GetMetadataConfigurationAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task UpdateMetadataJournalTableAsync_Updates_SendsThem()
    {
        UpdateBucketMetadataJournalTableConfigurationRequest? sent = null;
        _sdk.Setup(s => s.UpdateBucketMetadataJournalTableConfigurationAsync(
                It.IsAny<UpdateBucketMetadataJournalTableConfigurationRequest>(), CancellationToken.None))
            .Callback<UpdateBucketMetadataJournalTableConfigurationRequest, CancellationToken>((request, _) =>
                sent = request)
            .ReturnsAsync(new UpdateBucketMetadataJournalTableConfigurationResponse());
        var updates = new JournalTableConfigurationUpdates();

        await _client.UpdateMetadataJournalTableAsync(_faker.BucketName(), updates);

        Assert.Same(updates, sent!.JournalTableConfiguration);
    }
}
