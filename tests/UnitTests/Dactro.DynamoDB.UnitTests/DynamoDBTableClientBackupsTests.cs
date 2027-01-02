using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientBackupsTests
{
    private const string BackupArn =
        "arn:aws:dynamodb:us-east-1:111122223333:table/orders/backup/01700000000000-abcdefgh";

    private const string SecondBackupArn =
        "arn:aws:dynamodb:us-east-1:111122223333:table/orders/backup/01700000000001-ijklmnop";

    private readonly Faker _faker = FakerExtensions.Seeded(4102);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientBackupsTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task CreateBackupAsync_TableAndName_SendsThemAndReturnsTheDetails()
    {
        var table = _faker.TableName();
        var details = new BackupDetails { BackupArn = BackupArn, BackupStatus = BackupStatus.CREATING };
        _sdk.Setup(s => s.CreateBackupAsync(
                It.Is<CreateBackupRequest>(r => r.TableName == table && r.BackupName == "before-migration"),
                CancellationToken.None))
            .ReturnsAsync(new CreateBackupResponse { BackupDetails = details });

        Assert.Same(details, await _client.CreateBackupAsync(table, "before-migration"));
    }

    [Fact]
    public async Task CreateBackupAsync_InvalidName_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateBackupAsync(_faker.TableName(), "x"));

    [Fact]
    public async Task CreateBackupAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.CreateBackupAsync(It.IsAny<CreateBackupRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ContinuousBackupsUnavailableException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.CreateBackupAsync(_faker.TableName(), "nightly"));

        Assert.Equal("ContinuousBackupsUnavailableException", error.ErrorCode);
    }

    [Fact]
    public async Task GetBackupAsync_Arn_ReturnsTheDescription()
    {
        var description = new BackupDescription();
        _sdk.Setup(s => s.DescribeBackupAsync(It.Is<DescribeBackupRequest>(r => r.BackupArn == BackupArn),
                CancellationToken.None))
            .ReturnsAsync(new DescribeBackupResponse { BackupDescription = description });

        Assert.Same(description, await _client.GetBackupAsync(BackupArn));
    }

    [Fact]
    public async Task GetBackupAsync_Missing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DescribeBackupAsync(It.IsAny<DescribeBackupRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("BackupNotFoundException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetBackupAsync(BackupArn));

        Assert.Equal("BackupNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteBackupAsync_Arn_SendsTheDelete()
    {
        _sdk.Setup(s => s.DeleteBackupAsync(It.Is<DeleteBackupRequest>(r => r.BackupArn == BackupArn),
                CancellationToken.None))
            .ReturnsAsync(new DeleteBackupResponse());

        await _client.DeleteBackupAsync(BackupArn);

        _sdk.VerifyAll();
    }

    [Fact]
    public async Task DeleteBackupAsync_Missing_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteBackupAsync(It.IsAny<DeleteBackupRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("BackupNotFoundException"));

        await _client.DeleteBackupAsync(BackupArn);
    }

    [Fact]
    public async Task DeleteBackupAsync_InUse_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteBackupAsync(It.IsAny<DeleteBackupRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("BackupInUseException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.DeleteBackupAsync(BackupArn));
    }

    [Fact]
    public async Task DeleteBackupAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.DeleteBackupAsync(" "));

    [Fact]
    public async Task GetBackupsAsync_FiltersAndTwoPages_SendsFiltersAndStreamsEveryBackup()
    {
        var table = _faker.TableName();
        var after = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var before = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var sent = new List<ListBackupsRequest>();
        _sdk.Setup(s => s.ListBackupsAsync(It.IsAny<ListBackupsRequest>(), CancellationToken.None))
            .ReturnsAsync((ListBackupsRequest request, CancellationToken _) =>
            {
                sent.Add(request);
                return sent.Count == 1
                    ? new ListBackupsResponse
                    {
                        BackupSummaries = [new BackupSummary { BackupArn = BackupArn }],
                        LastEvaluatedBackupArn = BackupArn,
                    }
                    : new ListBackupsResponse { BackupSummaries = [new BackupSummary { BackupArn = SecondBackupArn }] };
            });

        var backups = await _client.GetBackupsAsync(new DynamoDBGetBackupsOptions
        {
            TableName = table,
            BackupType = BackupTypeFilter.ALL,
            CreatedAfter = after,
            CreatedBefore = before,
        }).ToListAsync();

        Assert.Equal([BackupArn, SecondBackupArn], backups.Select(backup => backup.BackupArn));
        Assert.Equal(table, sent[0].TableName);
        Assert.Equal(BackupTypeFilter.ALL, sent[0].BackupType);
        Assert.Equal(after.UtcDateTime, sent[0].TimeRangeLowerBound);
        Assert.Equal(before.UtcDateTime, sent[0].TimeRangeUpperBound);
        Assert.Null(sent[0].ExclusiveStartBackupArn);
        Assert.Equal(BackupArn, sent[1].ExclusiveStartBackupArn);
    }

    [Fact]
    public async Task RestoreFromBackupAsync_Request_SendsItAndReturnsTheNewTable()
    {
        var request = new RestoreTableFromBackupRequest { BackupArn = BackupArn, TargetTableName = "orders-restored" };
        var description = new TableDescription { TableName = "orders-restored" };
        _sdk.Setup(s => s.RestoreTableFromBackupAsync(request, CancellationToken.None))
            .ReturnsAsync(new RestoreTableFromBackupResponse { TableDescription = description });

        Assert.Same(description, await _client.RestoreFromBackupAsync(request));
    }

    [Fact]
    public async Task RestoreFromBackupAsync_NoBackup_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.RestoreFromBackupAsync(
            new RestoreTableFromBackupRequest { TargetTableName = "orders-restored" }));

    [Fact]
    public async Task RestoreFromBackupAsync_TargetInUse_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.RestoreTableFromBackupAsync(It.IsAny<RestoreTableFromBackupRequest>(),
                CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("TableAlreadyExistsException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.RestoreFromBackupAsync(
            new RestoreTableFromBackupRequest { BackupArn = BackupArn, TargetTableName = "orders" }));

        Assert.Equal("TableAlreadyExistsException", error.ErrorCode);
    }

    [Fact]
    public async Task GetContinuousBackupsAsync_Table_ReturnsTheDescription()
    {
        var description = new ContinuousBackupsDescription
        {
            ContinuousBackupsStatus = ContinuousBackupsStatus.ENABLED,
        };
        _sdk.Setup(s => s.DescribeContinuousBackupsAsync(It.IsAny<DescribeContinuousBackupsRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new DescribeContinuousBackupsResponse { ContinuousBackupsDescription = description });

        Assert.Same(description, await _client.GetContinuousBackupsAsync(_faker.TableName()));
    }

    [Fact]
    public async Task SetPointInTimeRecoveryAsync_EnableFor7Days_SendsTheSpecification()
    {
        var table = _faker.TableName();
        UpdateContinuousBackupsRequest? sent = null;
        _sdk.Setup(s => s.UpdateContinuousBackupsAsync(It.IsAny<UpdateContinuousBackupsRequest>(),
                CancellationToken.None))
            .Callback((UpdateContinuousBackupsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new UpdateContinuousBackupsResponse
            {
                ContinuousBackupsDescription = new ContinuousBackupsDescription(),
            });

        await _client.SetPointInTimeRecoveryAsync(table, true, 7);

        Assert.Equal(table, sent!.TableName);
        Assert.True(sent.PointInTimeRecoverySpecification.PointInTimeRecoveryEnabled);
        Assert.Equal(7, sent.PointInTimeRecoverySpecification.RecoveryPeriodInDays);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(36)]
    public async Task SetPointInTimeRecoveryAsync_PeriodOutOfRange_ThrowsArgumentOutOfRangeException(int days) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _client.SetPointInTimeRecoveryAsync(_faker.TableName(), true, days));

    [Fact]
    public async Task RestoreToPointInTimeAsync_Request_SendsItAndReturnsTheNewTable()
    {
        var request = new RestoreTableToPointInTimeRequest
        {
            SourceTableName = "orders",
            TargetTableName = "orders-at-noon",
            RestoreDateTime = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc),
        };
        var description = new TableDescription { TableName = "orders-at-noon" };
        _sdk.Setup(s => s.RestoreTableToPointInTimeAsync(request, CancellationToken.None))
            .ReturnsAsync(new RestoreTableToPointInTimeResponse { TableDescription = description });

        Assert.Same(description, await _client.RestoreToPointInTimeAsync(request));
    }

    [Fact]
    public async Task RestoreToPointInTimeAsync_NoSource_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.RestoreToPointInTimeAsync(
            new RestoreTableToPointInTimeRequest { TargetTableName = "orders-at-noon" }));

    [Fact]
    public async Task RestoreToPointInTimeAsync_RecoveryOff_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.RestoreTableToPointInTimeAsync(It.IsAny<RestoreTableToPointInTimeRequest>(),
                CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PointInTimeRecoveryUnavailableException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.RestoreToPointInTimeAsync(
            new RestoreTableToPointInTimeRequest { SourceTableName = "orders", TargetTableName = "orders-copy" }));
    }

    [Fact]
    public async Task CreateBackupAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.CreateBackupAsync(_faker.TableName(), "nightly", cancellation.Token));
    }
}
