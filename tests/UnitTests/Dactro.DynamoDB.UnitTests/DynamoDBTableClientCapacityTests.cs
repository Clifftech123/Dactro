using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientCapacityTests
{

    private readonly Faker _faker = FakerExtensions.Seeded(4108);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientCapacityTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task GetReplicaAutoScalingAsync_Table_ReturnsTheDescription()
    {
        var description = new TableAutoScalingDescription { TableName = _faker.TableName() };
        _sdk.Setup(s => s.DescribeTableReplicaAutoScalingAsync(It.IsAny<DescribeTableReplicaAutoScalingRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new DescribeTableReplicaAutoScalingResponse { TableAutoScalingDescription = description });

        Assert.Same(description, await _client.GetReplicaAutoScalingAsync(description.TableName));
    }

    [Fact]
    public async Task UpdateReplicaAutoScalingAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = new UpdateTableReplicaAutoScalingRequest { TableName = _faker.TableName() };
        var description = new TableAutoScalingDescription();
        _sdk.Setup(s => s.UpdateTableReplicaAutoScalingAsync(request, CancellationToken.None))
            .ReturnsAsync(new UpdateTableReplicaAutoScalingResponse { TableAutoScalingDescription = description });

        Assert.Same(description, await _client.UpdateReplicaAutoScalingAsync(request));
    }

    [Fact]
    public async Task UpdateReplicaAutoScalingAsync_NoTable_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UpdateReplicaAutoScalingAsync(new UpdateTableReplicaAutoScalingRequest()));

    [Fact]
    public async Task GetLimitsAsync_Account_ReturnsTheLimits()
    {
        _sdk.Setup(s => s.DescribeLimitsAsync(It.IsAny<DescribeLimitsRequest>(), CancellationToken.None))
            .ReturnsAsync(new DescribeLimitsResponse
            {
                AccountMaxReadCapacityUnits = 80_000,
                AccountMaxWriteCapacityUnits = 80_000,
                TableMaxReadCapacityUnits = 40_000,
                TableMaxWriteCapacityUnits = 40_000,
            });

        Assert.Equal(new DynamoDBAccountLimits(80_000, 80_000, 40_000, 40_000), await _client.GetLimitsAsync());
    }

    [Fact]
    public async Task GetLimitsAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DescribeLimitsAsync(It.IsAny<DescribeLimitsRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("AccessDeniedException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetLimitsAsync());
    }
}
