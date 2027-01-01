using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3BucketClientBucketsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3131);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3BucketClient _client;

    public S3BucketClientBucketsTests() => _client = new S3BucketClient(_sdk.Object);

    [Fact]
    public void Constructor_NullClient_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new S3BucketClient(null!));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("Has-Capitals")]
    [InlineData("under_score")]
    [InlineData("-starts-with-hyphen")]
    [InlineData("ends-with-period.")]
    [InlineData("two..periods")]
    [InlineData("192.168.5.4")]
    [InlineData("xn--reserved")]
    [InlineData("sthree-reserved")]
    [InlineData("amzn-s3-demo-reserved")]
    [InlineData("reserved-s3alias")]
    [InlineData("reserved--ol-s3")]
    [InlineData("reserved.mrap")]
    [InlineData("reserved--x-s3")]
    [InlineData("reserved--table-s3")]
    public async Task CreateAsync_InvalidName_ThrowsArgumentException(string bucketName)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync(bucketName));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_NameOf64Characters_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync(new string('a', 64)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_FiftyOneTags_ThrowsArgumentException()
    {
        var options = new S3CreateBucketOptions();
        for (var i = 0; i < 51; i++)
            options.Tags[$"k{i}"] = "v";

        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync("my.bucket-1", options));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_AccountRegionalNameWithoutSuffix_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync("logs",
            new S3CreateBucketOptions { Namespace = BucketNamespace.AccountRegional }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_Options_SendsLockOwnershipNamespaceAndTags()
    {
        PutBucketRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .Callback<PutBucketRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketResponse());
        var options = new S3CreateBucketOptions
        {
            ObjectLockEnabled = true,
            ObjectOwnership = ObjectOwnership.BucketOwnerPreferred,
            Namespace = BucketNamespace.AccountRegional,
        };
        options.Tags["team"] = "finance";

        await _client.CreateAsync("logs-111122223333-eu-west-1-an", options);

        Assert.Equal("logs-111122223333-eu-west-1-an", sent!.BucketName);
        Assert.True(sent.ObjectLockEnabledForBucket);
        Assert.Equal(ObjectOwnership.BucketOwnerPreferred, sent.ObjectOwnership);
        Assert.Equal(BucketNamespace.AccountRegional, sent.BucketNamespace);
        Assert.Equal(("team", "finance"), (Assert.Single(sent.PutBucketConfiguration.Tags).Key,
            sent.PutBucketConfiguration.Tags[0].Value));
    }

    [Fact]
    public async Task CreateAsync_NoOptions_SendsOnlyTheName()
    {
        PutBucketRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .Callback<PutBucketRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketResponse());

        await _client.CreateAsync("plain-bucket");

        Assert.Null(sent!.ObjectLockEnabledForBucket);
        Assert.Null(sent.ObjectOwnership);
        Assert.Null(sent.PutBucketConfiguration);
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_YouOwnTheBucket_DoesNotCreateIt()
    {
        ListBucketsRequest? listed = null;
        _sdk.Setup(s => s.ListBucketsAsync(It.IsAny<ListBucketsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ListBucketsRequest, CancellationToken>((request, _) => listed = request)
            .ReturnsAsync(new ListBucketsResponse
            {
                Buckets = [new S3Bucket { BucketName = "existing-bucket-2" }, new S3Bucket { BucketName = "existing-bucket" }],
            });

        Assert.False(await _client.CreateIfNotExistsAsync("existing-bucket"));

        Assert.Equal("existing-bucket", listed!.Prefix);

        _sdk.Verify(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_CreatedMeanwhile_ReturnsFalse()
    {
        SetupOwnedBuckets("existing-bucket-2");
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("owned")
            {
                StatusCode = HttpStatusCode.Conflict,
                ErrorCode = "BucketAlreadyOwnedByYou",
            });

        Assert.False(await _client.CreateIfNotExistsAsync("raced-bucket"));
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_NameTakenByAnotherAccount_ThrowsAwsServiceException()
    {
        SetupOwnedBuckets("existing-bucket-2");
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("taken")
            {
                StatusCode = HttpStatusCode.Conflict,
                ErrorCode = "BucketAlreadyExists",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.CreateIfNotExistsAsync("taken-bucket"));

        Assert.Equal("BucketAlreadyExists", error.ErrorCode);
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_OnlyAPrefixMatch_CreatesTheBucket()
    {
        SetupOwnedBuckets("new-bucket-old");
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .ReturnsAsync(new PutBucketResponse());

        Assert.True(await _client.CreateIfNotExistsAsync("new-bucket"));
    }

    [Theory]
    [InlineData("logs--use1-az4--x-s3", "use1-az4")]
    [InlineData("my-data--usw2-lax1-az1--x-s3", "usw2-lax1-az1")]
    public async Task CreateDirectoryBucketAsync_Name_SendsTheZoneFromTheName(string bucketName, string zoneId)
    {
        PutBucketRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .Callback<PutBucketRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketResponse());

        await _client.CreateDirectoryBucketAsync(bucketName);

        var configuration = sent!.PutBucketConfiguration;
        Assert.Equal((BucketType.Directory, DataRedundancy.SingleAvailabilityZone),
            (configuration.BucketInfo.Type, configuration.BucketInfo.DataRedundancy));
        Assert.Equal((LocationType.AvailabilityZone, zoneId), (configuration.Location.Type, configuration.Location.Name));
    }

    [Fact]
    public async Task CreateDirectoryBucketAsync_LocalZone_SendsSingleLocalZone()
    {
        PutBucketRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAsync(It.IsAny<PutBucketRequest>(), CancellationToken.None))
            .Callback<PutBucketRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketResponse());

        await _client.CreateDirectoryBucketAsync("edge--usw2-lax1-az1--x-s3", LocationType.LocalZone);

        Assert.Equal(DataRedundancy.SingleLocalZone, sent!.PutBucketConfiguration.BucketInfo.DataRedundancy);
        Assert.Equal(LocationType.LocalZone, sent.PutBucketConfiguration.Location.Type);
    }

    [Theory]
    [InlineData("general-purpose")]
    [InlineData("--use1-az4--x-s3")]
    [InlineData("has.period--use1-az4--x-s3")]
    [InlineData("nozone--x-s3")]
    public async Task CreateDirectoryBucketAsync_NotADirectoryBucketName_ThrowsArgumentException(string bucketName)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateDirectoryBucketAsync(bucketName));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteAsync_MissingBucket_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteBucketAsync(It.IsAny<DeleteBucketRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("missing") { StatusCode = HttpStatusCode.NotFound, ErrorCode = "NoSuchBucket" });

        await _client.DeleteAsync(_faker.BucketName());
    }

    [Fact]
    public async Task ExistsAsync_Forbidden_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.HeadBucketAsync(It.IsAny<HeadBucketRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("denied") { StatusCode = HttpStatusCode.Forbidden });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.ExistsAsync(_faker.BucketName()));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task GetRegionAsync_Bucket_ReturnsTheRegionFromHead()
    {
        _sdk.Setup(s => s.HeadBucketAsync(It.IsAny<HeadBucketRequest>(), CancellationToken.None))
            .ReturnsAsync(new HeadBucketResponse { BucketRegion = "eu-west-1" });

        Assert.Equal("eu-west-1", await _client.GetRegionAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetBucketsAsync_TwoPages_FollowsTheTokenAndMapsBuckets()
    {
        var requests = new List<(string?, string?, string?, int?)>();
        _sdk.Setup(s => s.ListBucketsAsync(It.IsAny<ListBucketsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ListBucketsRequest, CancellationToken>((request, _) =>
                requests.Add((request.Prefix, request.BucketRegion, request.ContinuationToken, request.MaxBuckets)))
            .ReturnsAsync(() => requests.Count == 1
                ? new ListBucketsResponse
                {
                    Buckets =
                    [
                        new S3Bucket
                        {
                            BucketName = "logs-a",
                            BucketRegion = "eu-west-1",
                            BucketArn = "arn:aws:s3:::logs-a",
                            CreationDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                        },
                    ],
                    ContinuationToken = "next",
                }
                : new ListBucketsResponse { Buckets = [new S3Bucket { BucketName = "logs-b" }] });

        var buckets = await _client.GetBucketsAsync("logs-", "eu-west-1").ToListAsync();

        Assert.Equal([("logs-", "eu-west-1", null, 10_000), ("logs-", "eu-west-1", "next", 10_000)], requests);
        Assert.Equal(new S3BucketDetails("logs-a", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "eu-west-1",
            "arn:aws:s3:::logs-a"), buckets[0]);
        Assert.Equal("logs-b", buckets[1].Name);
    }

    [Fact]
    public async Task GetDirectoryBucketsAsync_TwoPages_FollowsTheToken()
    {
        var tokens = new List<string?>();
        _sdk.Setup(s => s.ListDirectoryBucketsAsync(It.IsAny<ListDirectoryBucketsRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ListDirectoryBucketsRequest, CancellationToken>((request, _) =>
                tokens.Add(request.ContinuationToken))
            .ReturnsAsync(() => tokens.Count == 1
                ? new ListDirectoryBucketsResponse
                {
                    Buckets = [new S3Bucket { BucketName = "a--use1-az4--x-s3" }],
                    ContinuationToken = "next",
                }
                : new ListDirectoryBucketsResponse { Buckets = [new S3Bucket { BucketName = "b--use1-az4--x-s3" }] });

        var names = await _client.GetDirectoryBucketsAsync().Select(bucket => bucket.Name).ToListAsync();

        Assert.Equal([null, "next"], tokens);
        Assert.Equal(["a--use1-az4--x-s3", "b--use1-az4--x-s3"], names);
    }

    private void SetupOwnedBuckets(params string[] names) =>
        _sdk.Setup(s => s.ListBucketsAsync(It.IsAny<ListBucketsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListBucketsResponse { Buckets = names.Select(n => new S3Bucket { BucketName = n }).ToList() });
}
