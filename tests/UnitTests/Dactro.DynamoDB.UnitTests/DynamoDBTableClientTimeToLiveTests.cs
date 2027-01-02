using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientTimeToLiveTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4109);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientTimeToLiveTests() => _client = new DynamoDBTableClient(_sdk.Object);

    private CreateTableRequest NewTable() => new()
    {
        TableName = _faker.TableName(),
        KeySchema = [new KeySchemaElement("pk", KeyType.HASH), new KeySchemaElement("sk", KeyType.RANGE)],
        AttributeDefinitions =
        [
            new AttributeDefinition("pk", ScalarAttributeType.S),
            new AttributeDefinition("sk", ScalarAttributeType.S),
        ],
        BillingMode = BillingMode.PAY_PER_REQUEST,
    };

    [Fact]
    public async Task GetTimeToLiveAsync_Table_ReturnsTheSettings()
    {
        var description = new TimeToLiveDescription
        {
            AttributeName = "expiresAt",
            TimeToLiveStatus = TimeToLiveStatus.ENABLED,
        };
        _sdk.Setup(s => s.DescribeTimeToLiveAsync(It.IsAny<DescribeTimeToLiveRequest>(), CancellationToken.None))
            .ReturnsAsync(new DescribeTimeToLiveResponse { TimeToLiveDescription = description });

        Assert.Same(description, await _client.GetTimeToLiveAsync(_faker.TableName()));
    }

    [Fact]
    public async Task SetTimeToLiveAsync_Enable_SendsTheAttributeAndState()
    {
        var table = _faker.TableName();
        UpdateTimeToLiveRequest? sent = null;
        _sdk.Setup(s => s.UpdateTimeToLiveAsync(It.IsAny<UpdateTimeToLiveRequest>(), CancellationToken.None))
            .Callback((UpdateTimeToLiveRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new UpdateTimeToLiveResponse());

        await _client.SetTimeToLiveAsync(table, "expiresAt", true);

        Assert.Equal(table, sent!.TableName);
        Assert.Equal("expiresAt", sent.TimeToLiveSpecification.AttributeName);
        Assert.True(sent.TimeToLiveSpecification.Enabled);
    }

    [Fact]
    public async Task SetTimeToLiveAsync_ChangedWithinTheHour_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.UpdateTimeToLiveAsync(It.IsAny<UpdateTimeToLiveRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ValidationException"));

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.SetTimeToLiveAsync(_faker.TableName(), "expiresAt", false));
    }

    [Fact]
    public async Task SetTimeToLiveAsync_BlankAttribute_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetTimeToLiveAsync(_faker.TableName(), "", true));
}
