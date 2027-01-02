using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientStreamingTests
{
    private const string StreamArn = "arn:aws:kinesis:us-east-1:111122223333:stream/orders-changes";

    private readonly Faker _faker = FakerExtensions.Seeded(4104);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientStreamingTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task EnableKinesisStreamingAsync_WithPrecision_SendsItAndReturnsTheStatus()
    {
        var table = _faker.TableName();
        EnableKinesisStreamingDestinationRequest? sent = null;
        _sdk.Setup(s => s.EnableKinesisStreamingDestinationAsync(
                It.IsAny<EnableKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .Callback((EnableKinesisStreamingDestinationRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new EnableKinesisStreamingDestinationResponse
            {
                DestinationStatus = DestinationStatus.ENABLING,
            });

        var status = await _client.EnableKinesisStreamingAsync(table, StreamArn,
            ApproximateCreationDateTimePrecision.MICROSECOND);

        Assert.Equal(DestinationStatus.ENABLING, status);
        Assert.Equal(table, sent!.TableName);
        Assert.Equal(StreamArn, sent.StreamArn);
        Assert.Equal(ApproximateCreationDateTimePrecision.MICROSECOND,
            sent.EnableKinesisStreamingConfiguration.ApproximateCreationDateTimePrecision);
    }

    [Fact]
    public async Task EnableKinesisStreamingAsync_NoPrecision_SendsNoConfiguration()
    {
        EnableKinesisStreamingDestinationRequest? sent = null;
        _sdk.Setup(s => s.EnableKinesisStreamingDestinationAsync(
                It.IsAny<EnableKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .Callback((EnableKinesisStreamingDestinationRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new EnableKinesisStreamingDestinationResponse());

        await _client.EnableKinesisStreamingAsync(_faker.TableName(), StreamArn);

        Assert.Null(sent!.EnableKinesisStreamingConfiguration);
    }

    [Fact]
    public async Task EnableKinesisStreamingAsync_BlankStream_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.EnableKinesisStreamingAsync(_faker.TableName(), ""));

    [Fact]
    public async Task UpdateKinesisStreamingAsync_Precision_SendsIt()
    {
        UpdateKinesisStreamingDestinationRequest? sent = null;
        _sdk.Setup(s => s.UpdateKinesisStreamingDestinationAsync(
                It.IsAny<UpdateKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .Callback((UpdateKinesisStreamingDestinationRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new UpdateKinesisStreamingDestinationResponse
            {
                DestinationStatus = DestinationStatus.UPDATING,
            });

        var status = await _client.UpdateKinesisStreamingAsync(_faker.TableName(), StreamArn,
            ApproximateCreationDateTimePrecision.MILLISECOND);

        Assert.Equal(DestinationStatus.UPDATING, status);
        Assert.Equal(ApproximateCreationDateTimePrecision.MILLISECOND,
            sent!.UpdateKinesisStreamingConfiguration.ApproximateCreationDateTimePrecision);
    }

    [Fact]
    public async Task UpdateKinesisStreamingAsync_NullPrecision_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _client.UpdateKinesisStreamingAsync(_faker.TableName(), StreamArn, null!));

    [Fact]
    public async Task DisableKinesisStreamingAsync_Stream_ReturnsTheStatus()
    {
        _sdk.Setup(s => s.DisableKinesisStreamingDestinationAsync(
                It.Is<DisableKinesisStreamingDestinationRequest>(r => r.StreamArn == StreamArn),
                CancellationToken.None))
            .ReturnsAsync(new DisableKinesisStreamingDestinationResponse
            {
                DestinationStatus = DestinationStatus.DISABLING,
            });

        Assert.Equal(DestinationStatus.DISABLING,
            await _client.DisableKinesisStreamingAsync(_faker.TableName(), StreamArn));
    }

    [Fact]
    public async Task DisableKinesisStreamingAsync_NotStreaming_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DisableKinesisStreamingDestinationAsync(
                It.IsAny<DisableKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ValidationException"));

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DisableKinesisStreamingAsync(_faker.TableName(), StreamArn));
    }

    [Fact]
    public async Task GetKinesisStreamingDestinationsAsync_Table_ReturnsTheDestinations()
    {
        var destination = new KinesisDataStreamDestination { StreamArn = StreamArn };
        _sdk.Setup(s => s.DescribeKinesisStreamingDestinationAsync(
                It.IsAny<DescribeKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .ReturnsAsync(new DescribeKinesisStreamingDestinationResponse
            {
                KinesisDataStreamDestinations = [destination],
            });

        Assert.Same(destination, Assert.Single(await _client.GetKinesisStreamingDestinationsAsync(_faker.TableName())));
    }

    [Fact]
    public async Task GetKinesisStreamingDestinationsAsync_None_ReturnsEmpty()
    {
        _sdk.Setup(s => s.DescribeKinesisStreamingDestinationAsync(
                It.IsAny<DescribeKinesisStreamingDestinationRequest>(), CancellationToken.None))
            .ReturnsAsync(new DescribeKinesisStreamingDestinationResponse());

        Assert.Empty(await _client.GetKinesisStreamingDestinationsAsync(_faker.TableName()));
    }

    [Fact]
    public async Task EnableKinesisStreamingAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.EnableKinesisStreamingAsync(_faker.TableName(), StreamArn, cancellationToken: cancellation.Token));
    }
}
