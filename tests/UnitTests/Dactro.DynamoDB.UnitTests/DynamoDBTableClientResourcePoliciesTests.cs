using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientResourcePoliciesTests
{
    private const string TableArn = "arn:aws:dynamodb:us-east-1:111122223333:table/orders";
    private const string Policy = """{"Version":"2012-10-17","Statement":[]}""";

    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientResourcePoliciesTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task GetResourcePolicyAsync_Set_ReturnsThePolicyAndRevision()
    {
        _sdk.Setup(s => s.GetResourcePolicyAsync(It.Is<GetResourcePolicyRequest>(r => r.ResourceArn == TableArn),
                CancellationToken.None))
            .ReturnsAsync(new GetResourcePolicyResponse { Policy = Policy, RevisionId = "1700000000000" });

        Assert.Equal(new DynamoDBResourcePolicy(Policy, "1700000000000"),
            await _client.GetResourcePolicyAsync(TableArn));
    }

    [Fact]
    public async Task GetResourcePolicyAsync_None_ReturnsNull()
    {
        _sdk.Setup(s => s.GetResourcePolicyAsync(It.IsAny<GetResourcePolicyRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PolicyNotFoundException"));

        Assert.Null(await _client.GetResourcePolicyAsync(TableArn));
    }

    [Fact]
    public async Task GetResourcePolicyAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetResourcePolicyAsync(It.IsAny<GetResourcePolicyRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("AccessDeniedException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetResourcePolicyAsync(TableArn));
    }

    [Fact]
    public async Task SetResourcePolicyAsync_PolicyAndRevision_SendsThemAndReturnsTheNewRevision()
    {
        PutResourcePolicyRequest? sent = null;
        _sdk.Setup(s => s.PutResourcePolicyAsync(It.IsAny<PutResourcePolicyRequest>(), CancellationToken.None))
            .Callback((PutResourcePolicyRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new PutResourcePolicyResponse { RevisionId = "1700000000001" });

        var revision = await _client.SetResourcePolicyAsync(TableArn, Policy, "1700000000000");

        Assert.Equal("1700000000001", revision);
        Assert.Equal(TableArn, sent!.ResourceArn);
        Assert.Equal(Policy, sent.Policy);
        Assert.Equal("1700000000000", sent.ExpectedRevisionId);
    }

    [Fact]
    public async Task SetResourcePolicyAsync_RevisionChanged_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.PutResourcePolicyAsync(It.IsAny<PutResourcePolicyRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PolicyNotFoundException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.SetResourcePolicyAsync(TableArn, Policy, "stale"));

        Assert.Equal("PolicyNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task SetResourcePolicyAsync_BlankPolicy_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetResourcePolicyAsync(TableArn, " "));

    [Fact]
    public async Task DeleteResourcePolicyAsync_None_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteResourcePolicyAsync(It.IsAny<DeleteResourcePolicyRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PolicyNotFoundException"));

        await _client.DeleteResourcePolicyAsync(TableArn);
    }

    [Fact]
    public async Task DeleteResourcePolicyAsync_RevisionDoesNotMatch_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteResourcePolicyAsync(It.IsAny<DeleteResourcePolicyRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PolicyNotFoundException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteResourcePolicyAsync(TableArn, "7"));

        Assert.Equal("PolicyNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteResourcePolicyAsync_Revision_SendsIt()
    {
        _sdk.Setup(s => s.DeleteResourcePolicyAsync(
                It.Is<DeleteResourcePolicyRequest>(r => r.ResourceArn == TableArn && r.ExpectedRevisionId == "7"),
                CancellationToken.None))
            .ReturnsAsync(new DeleteResourcePolicyResponse());

        await _client.DeleteResourcePolicyAsync(TableArn, "7");

        _sdk.VerifyAll();
    }

    [Fact]
    public async Task GetResourcePolicyAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetResourcePolicyAsync(""));

    [Fact]
    public async Task SetResourcePolicyAsync_ConfirmRemoveSelfAccess_SendsIt()
    {
        _sdk.Setup(s => s.PutResourcePolicyAsync(
                It.Is<PutResourcePolicyRequest>(r => r.ConfirmRemoveSelfResourceAccess == true),
                CancellationToken.None))
            .ReturnsAsync(new PutResourcePolicyResponse { RevisionId = "1700000000002" });

        Assert.Equal("1700000000002",
            await _client.SetResourcePolicyAsync(TableArn, Policy, confirmRemoveSelfResourceAccess: true));
    }
}
