using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientTagsTests
{
    private const string TableArn = "arn:aws:dynamodb:us-east-1:111122223333:table/orders";

    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientTagsTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task GetTagsAsync_TwoPages_ReturnsEveryTag()
    {
        var calls = 0;
        _sdk.Setup(s => s.ListTagsOfResourceAsync(It.Is<ListTagsOfResourceRequest>(r => r.ResourceArn == TableArn),
                CancellationToken.None))
            .ReturnsAsync(() => ++calls == 1
                ? new ListTagsOfResourceResponse
                {
                    Tags = [new Tag { Key = "team", Value = "orders" }],
                    NextToken = "n",
                }
                : new ListTagsOfResourceResponse { Tags = [new Tag { Key = "env", Value = "test" }] });

        var tags = await _client.GetTagsAsync(TableArn);

        Assert.Equal(new Dictionary<string, string> { ["team"] = "orders", ["env"] = "test" }, tags);
    }

    [Fact]
    public async Task GetTagsAsync_None_ReturnsEmpty()
    {
        _sdk.Setup(s => s.ListTagsOfResourceAsync(It.IsAny<ListTagsOfResourceRequest>(), CancellationToken.None))
            .ReturnsAsync(new ListTagsOfResourceResponse());

        Assert.Empty(await _client.GetTagsAsync(TableArn));
    }

    [Fact]
    public async Task AddTagsAsync_Tags_SendsThem()
    {
        TagResourceRequest? sent = null;
        _sdk.Setup(s => s.TagResourceAsync(It.IsAny<TagResourceRequest>(), CancellationToken.None))
            .Callback((TagResourceRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new TagResourceResponse());

        await _client.AddTagsAsync(TableArn, new Dictionary<string, string> { ["team"] = "orders", ["env"] = "" });

        Assert.Equal(TableArn, sent!.ResourceArn);
        Assert.Equal([("team", "orders"), ("env", "")], sent.Tags.Select(tag => (tag.Key, tag.Value)));
    }

    [Fact]
    public async Task AddTagsAsync_51Tags_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AddTagsAsync(TableArn,
            Enumerable.Range(0, 51).ToDictionary(i => $"key{i}", _ => "value")));

    [Fact]
    public async Task AddTagsAsync_NoTags_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AddTagsAsync(TableArn,
            new Dictionary<string, string>()));

    [Fact]
    public async Task AddTagsAsync_KeyLongerThan128_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AddTagsAsync(TableArn,
            new Dictionary<string, string> { [new string('k', 129)] = "value" }));

    [Fact]
    public async Task AddTagsAsync_ValueLongerThan256_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AddTagsAsync(TableArn,
            new Dictionary<string, string> { ["team"] = new string('v', 257) }));

    [Fact]
    public async Task AddTagsAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.TagResourceAsync(It.IsAny<TagResourceRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("LimitExceededException"));

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.AddTagsAsync(TableArn, new Dictionary<string, string> { ["team"] = "orders" }));
    }

    [Fact]
    public async Task RemoveTagsAsync_Keys_SendsThem()
    {
        _sdk.Setup(s => s.UntagResourceAsync(
                It.Is<UntagResourceRequest>(r => r.ResourceArn == TableArn && r.TagKeys.SequenceEqual(new[] { "env" })),
                CancellationToken.None))
            .ReturnsAsync(new UntagResourceResponse());

        await _client.RemoveTagsAsync(TableArn, ["env"]);

        _sdk.VerifyAll();
    }

    [Fact]
    public async Task RemoveTagsAsync_NoKeys_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.RemoveTagsAsync(TableArn, []));

    [Fact]
    public async Task GetTagsAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetTagsAsync(TableArn, cancellation.Token));
    }
}
