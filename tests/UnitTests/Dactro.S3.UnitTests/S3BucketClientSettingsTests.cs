using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3BucketClientSettingsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4242);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3BucketClient _client;

    public S3BucketClientSettingsTests() => _client = new S3BucketClient(_sdk.Object);

    [Fact]
    public async Task GetVersioningAsync_NeverSet_ReturnsOff()
    {
        _sdk.Setup(s => s.GetBucketVersioningAsync(It.IsAny<GetBucketVersioningRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketVersioningResponse());

        Assert.Equal(VersionStatus.Off, (await _client.GetVersioningAsync(_faker.BucketName())).Status);
    }

    [Fact]
    public async Task SetVersioningAsync_Off_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetVersioningAsync(_faker.BucketName(),
            new S3BucketVersioningConfig { Status = VersionStatus.Off }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetVersioningAsync_MfaCodes_SendsThem()
    {
        PutBucketVersioningRequest? sent = null;
        _sdk.Setup(s => s.PutBucketVersioningAsync(It.IsAny<PutBucketVersioningRequest>(), CancellationToken.None))
            .Callback<PutBucketVersioningRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketVersioningResponse());
        var mfa = new MfaCodes { SerialNumber = "arn:aws:iam::1:mfa/root", AuthenticationValue = "123456" };

        await _client.SetVersioningAsync(_faker.BucketName(),
            new S3BucketVersioningConfig { Status = VersionStatus.Enabled, EnableMfaDelete = true }, mfa);

        Assert.Same(mfa, sent!.MfaCodes);
        Assert.True(sent.VersioningConfig.EnableMfaDelete);
    }

    [Fact]
    public async Task GetTagsAsync_NoTagSet_ReturnsEmpty()
    {
        _sdk.Setup(s => s.GetBucketTaggingAsync(It.IsAny<GetBucketTaggingRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none") { StatusCode = HttpStatusCode.NotFound, ErrorCode = "NoSuchTagSet" });

        Assert.Empty(await _client.GetTagsAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task SetTagsAsync_Empty_DeletesTheTags()
    {
        _sdk.Setup(s => s.DeleteBucketTaggingAsync(It.IsAny<DeleteBucketTaggingRequest>(), CancellationToken.None))
            .ReturnsAsync(new DeleteBucketTaggingResponse());

        await _client.SetTagsAsync(_faker.BucketName(), new Dictionary<string, string>());

        _sdk.Verify(s => s.DeleteBucketTaggingAsync(It.IsAny<DeleteBucketTaggingRequest>(), CancellationToken.None));
    }

    [Fact]
    public async Task SetTagsAsync_FiftyTags_SendsThemAll()
    {
        PutBucketTaggingRequest? sent = null;
        _sdk.Setup(s => s.PutBucketTaggingAsync(It.IsAny<PutBucketTaggingRequest>(), CancellationToken.None))
            .Callback<PutBucketTaggingRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketTaggingResponse());

        await _client.SetTagsAsync(_faker.BucketName(), Enumerable.Range(0, 50).ToDictionary(i => $"k{i}", _ => "v"));

        Assert.Equal(50, sent!.TagSet.Count);
    }

    [Fact]
    public async Task SetTagsAsync_FiftyOneTags_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetTagsAsync(_faker.BucketName(),
            Enumerable.Range(0, 51).ToDictionary(i => $"k{i}", _ => "v")));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetPolicyAsync_Policy_ReturnsIt()
    {
        _sdk.Setup(s => s.GetBucketPolicyAsync(It.IsAny<GetBucketPolicyRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyResponse { Policy = "{\"Version\":\"2012-10-17\"}", HttpStatusCode = HttpStatusCode.OK });

        Assert.Equal("{\"Version\":\"2012-10-17\"}", await _client.GetPolicyAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetPolicyAsync_NoSuchBucketPolicyDocument_ReturnsNull()
    {
        _sdk.Setup(s => s.GetBucketPolicyAsync(It.IsAny<GetBucketPolicyRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyResponse
            {
                HttpStatusCode = HttpStatusCode.NotFound,
                Policy = "<Error><Code>NoSuchBucketPolicy</Code><Message>none</Message></Error>",
            });

        Assert.Null(await _client.GetPolicyAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetPolicyAsync_AccessDeniedDocument_ThrowsWithTheErrorFromTheDocument()
    {
        _sdk.Setup(s => s.GetBucketPolicyAsync(It.IsAny<GetBucketPolicyRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyResponse
            {
                HttpStatusCode = HttpStatusCode.Forbidden,
                Policy = "<Error><Code>AccessDenied</Code><Message>Access Denied</Message>" +
                    "<RequestId>REQ1</RequestId></Error>",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetPolicyAsync(_faker.BucketName()));

        Assert.Equal((HttpStatusCode.Forbidden, "AccessDenied", "REQ1"), (error.StatusCode, error.ErrorCode, error.RequestId));
    }

    [Fact]
    public async Task GetPolicyAsync_ErrorWithoutADocument_ThrowsWithTheStatus()
    {
        _sdk.Setup(s => s.GetBucketPolicyAsync(It.IsAny<GetBucketPolicyRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyResponse { HttpStatusCode = HttpStatusCode.InternalServerError });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetPolicyAsync(_faker.BucketName()));

        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
    }

    [Fact]
    public async Task GetPolicyAsync_ErrorDocumentWithADtd_ThrowsWithoutExpandingIt()
    {
        _sdk.Setup(s => s.GetBucketPolicyAsync(It.IsAny<GetBucketPolicyRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyResponse
            {
                HttpStatusCode = HttpStatusCode.NotFound,
                Policy = "<!DOCTYPE Error [<!ENTITY code \"NoSuchBucketPolicy\">]><Error><Code>&code;</Code></Error>",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetPolicyAsync(_faker.BucketName()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Null(error.ErrorCode);
    }

    [Fact]
    public async Task SetPolicyAsync_LargerThan20Kb_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetPolicyAsync(_faker.BucketName(), new string('a', 20 * 1024 + 1)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetPolicyAsync_ConfirmRemoveSelfAccess_SendsIt()
    {
        PutBucketPolicyRequest? sent = null;
        _sdk.Setup(s => s.PutBucketPolicyAsync(It.IsAny<PutBucketPolicyRequest>(), CancellationToken.None))
            .Callback<PutBucketPolicyRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketPolicyResponse());

        await _client.SetPolicyAsync(_faker.BucketName(), "{}", confirmRemoveSelfBucketAccess: true);

        Assert.True(sent!.ConfirmRemoveSelfBucketAccess);
    }

    [Fact]
    public async Task IsPolicyPublicAsync_NoPolicy_ReturnsFalse()
    {
        _sdk.Setup(s => s.GetBucketPolicyStatusAsync(It.IsAny<GetBucketPolicyStatusRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none") { StatusCode = HttpStatusCode.NotFound, ErrorCode = "NoSuchBucketPolicy" });

        Assert.False(await _client.IsPolicyPublicAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task IsPolicyPublicAsync_PublicPolicy_ReturnsTrue()
    {
        _sdk.Setup(s => s.GetBucketPolicyStatusAsync(It.IsAny<GetBucketPolicyStatusRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketPolicyStatusResponse { PolicyStatus = new PolicyStatus { IsPublic = true } });

        Assert.True(await _client.IsPolicyPublicAsync(_faker.BucketName()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task SetCorsAsync_RuleCountOutOfRange_ThrowsArgumentException(int count)
    {
        var cors = new CORSConfiguration { Rules = Enumerable.Range(0, count).Select(_ => new CORSRule()).ToList() };

        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetCorsAsync(_faker.BucketName(), cors));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCorsAsync_NotSet_ReturnsNull()
    {
        _sdk.Setup(s => s.GetCORSConfigurationAsync(It.IsAny<GetCORSConfigurationRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchCORSConfiguration",
            });

        Assert.Null(await _client.GetCorsAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetLifecycleAsync_Rules_ReturnsThemWithTheMinimumSize()
    {
        var rule = new LifecycleRule { Id = "r" };
        _sdk.Setup(s => s.GetLifecycleConfigurationAsync(It.IsAny<GetLifecycleConfigurationRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new GetLifecycleConfigurationResponse
            {
                Configuration = new LifecycleConfiguration { Rules = [rule] },
                TransitionDefaultMinimumObjectSize = TransitionDefaultMinimumObjectSize.VariesByStorageClass,
            });

        var lifecycle = await _client.GetLifecycleAsync(_faker.BucketName());

        Assert.Same(rule, Assert.Single(lifecycle!.Rules));
        Assert.Equal(TransitionDefaultMinimumObjectSize.VariesByStorageClass, lifecycle.TransitionDefaultMinimumObjectSize);
    }

    [Fact]
    public async Task GetLifecycleAsync_EmptyConfiguration_ReturnsNull()
    {
        _sdk.Setup(s => s.GetLifecycleConfigurationAsync(It.IsAny<GetLifecycleConfigurationRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new GetLifecycleConfigurationResponse { Configuration = new LifecycleConfiguration() });

        Assert.Null(await _client.GetLifecycleAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task SetLifecycleAsync_MinimumSize_SendsIt()
    {
        PutLifecycleConfigurationRequest? sent = null;
        _sdk.Setup(s => s.PutLifecycleConfigurationAsync(It.IsAny<PutLifecycleConfigurationRequest>(),
                CancellationToken.None))
            .Callback<PutLifecycleConfigurationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutLifecycleConfigurationResponse());

        await _client.SetLifecycleAsync(_faker.BucketName(), new S3BucketLifecycle([new LifecycleRule { Id = "r" }])
        {
            TransitionDefaultMinimumObjectSize = TransitionDefaultMinimumObjectSize.VariesByStorageClass,
        });

        Assert.Equal("r", Assert.Single(sent!.Configuration.Rules).Id);
        Assert.Equal(TransitionDefaultMinimumObjectSize.VariesByStorageClass, sent.TransitionDefaultMinimumObjectSize);
    }

    [Fact]
    public async Task SetLifecycleAsync_NoRules_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetLifecycleAsync(_faker.BucketName(), new S3BucketLifecycle([])));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetEncryptionAsync_NoRule_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetEncryptionAsync(_faker.BucketName(), new ServerSideEncryptionConfiguration()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetObjectOwnershipAsync_NotSet_ReturnsNull()
    {
        _sdk.Setup(s => s.GetBucketOwnershipControlsAsync(It.IsAny<GetBucketOwnershipControlsRequest>(),
                CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "OwnershipControlsNotFoundError",
            });

        Assert.Null(await _client.GetObjectOwnershipAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task SetObjectOwnershipAsync_Ownership_SendsOneRule()
    {
        PutBucketOwnershipControlsRequest? sent = null;
        _sdk.Setup(s => s.PutBucketOwnershipControlsAsync(It.IsAny<PutBucketOwnershipControlsRequest>(),
                CancellationToken.None))
            .Callback<PutBucketOwnershipControlsRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketOwnershipControlsResponse());

        await _client.SetObjectOwnershipAsync(_faker.BucketName(), ObjectOwnership.ObjectWriter);

        Assert.Equal(ObjectOwnership.ObjectWriter, Assert.Single(sent!.OwnershipControls.Rules).ObjectOwnership);
    }

    [Fact]
    public async Task GetPublicAccessBlockAsync_NotSet_ReturnsNull()
    {
        _sdk.Setup(s => s.GetPublicAccessBlockAsync(It.IsAny<GetPublicAccessBlockRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchPublicAccessBlockConfiguration",
            });

        Assert.Null(await _client.GetPublicAccessBlockAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetAccessControlListAsync_Grants_ReturnsOwnerAndGrants()
    {
        var owner = new Owner { Id = "owner" };
        var grant = new S3Grant { Permission = S3Permission.FULL_CONTROL };
        _sdk.Setup(s => s.GetBucketAclAsync(It.IsAny<GetBucketAclRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketAclResponse { Owner = owner, Grants = [grant] });

        var acl = await _client.GetAccessControlListAsync(_faker.BucketName());

        Assert.Same(owner, acl.Owner);
        Assert.Same(grant, Assert.Single(acl.Grants));
    }

    [Fact]
    public async Task SetAccessControlListAsync_Grants_SendsThePolicy()
    {
        PutBucketAclRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAclAsync(It.IsAny<PutBucketAclRequest>(), CancellationToken.None))
            .Callback<PutBucketAclRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketAclResponse());
        var acl = new S3AccessControlList { Owner = new Owner { Id = "owner" } };

        await _client.SetAccessControlListAsync(_faker.BucketName(), acl);

        Assert.Same(acl, sent!.AccessControlPolicy);
        Assert.Null(sent.ACL);
    }

    [Fact]
    public async Task SetWebsiteAsync_IndexAndRedirect_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetWebsiteAsync(_faker.BucketName(),
            new WebsiteConfiguration
            {
                IndexDocumentSuffix = "index.html",
                RedirectAllRequestsTo = new RoutingRuleRedirect { HostName = "example.com" },
            }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetWebsiteAsync_Neither_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetWebsiteAsync(_faker.BucketName(), new WebsiteConfiguration()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetLoggingAsync_NoTarget_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetLoggingAsync(_faker.BucketName(), new S3BucketLoggingConfig()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteLoggingAsync_Bucket_SendsAnEmptyConfiguration()
    {
        PutBucketLoggingRequest? sent = null;
        _sdk.Setup(s => s.PutBucketLoggingAsync(It.IsAny<PutBucketLoggingRequest>(), CancellationToken.None))
            .Callback<PutBucketLoggingRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketLoggingResponse());

        await _client.DeleteLoggingAsync(_faker.BucketName());

        Assert.Null(sent!.LoggingConfig.TargetBucketName);
    }

    [Fact]
    public async Task GetNotificationsAsync_Destinations_MapsEveryKind()
    {
        var topic = new TopicConfiguration { Id = "t" };
        var queue = new QueueConfiguration { Id = "q" };
        var function = new LambdaFunctionConfiguration { Id = "f" };
        _sdk.Setup(s => s.GetBucketNotificationAsync(It.IsAny<GetBucketNotificationRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetBucketNotificationResponse
            {
                TopicConfigurations = [topic],
                QueueConfigurations = [queue],
                LambdaFunctionConfigurations = [function],
                EventBridgeConfiguration = new EventBridgeConfiguration(),
            });

        var notifications = await _client.GetNotificationsAsync(_faker.BucketName());

        Assert.Same(topic, Assert.Single(notifications.Topics));
        Assert.Same(queue, Assert.Single(notifications.Queues));
        Assert.Same(function, Assert.Single(notifications.LambdaFunctions));
        Assert.True(notifications.EventBridgeEnabled);
    }

    [Fact]
    public async Task SetNotificationsAsync_SkipValidation_SendsEveryDestination()
    {
        PutBucketNotificationRequest? sent = null;
        _sdk.Setup(s => s.PutBucketNotificationAsync(It.IsAny<PutBucketNotificationRequest>(), CancellationToken.None))
            .Callback<PutBucketNotificationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketNotificationResponse());
        var notifications = new S3BucketNotifications { Queues = [new QueueConfiguration { Id = "q" }] };

        await _client.SetNotificationsAsync(_faker.BucketName(), notifications, skipDestinationValidation: true);

        Assert.Equal("q", Assert.Single(sent!.QueueConfigurations).Id);
        Assert.Empty(sent.TopicConfigurations);
        Assert.Null(sent.EventBridgeConfiguration);
        Assert.True(sent.SkipDestinationValidation);
    }

    [Fact]
    public async Task SetReplicationAsync_NoRole_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetReplicationAsync(_faker.BucketName(),
            new ReplicationConfiguration { Rules = [new ReplicationRule()] }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetReplicationAsync_Token_SendsIt()
    {
        PutBucketReplicationRequest? sent = null;
        _sdk.Setup(s => s.PutBucketReplicationAsync(It.IsAny<PutBucketReplicationRequest>(), CancellationToken.None))
            .Callback<PutBucketReplicationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketReplicationResponse());

        await _client.SetReplicationAsync(_faker.BucketName(),
            new ReplicationConfiguration { Role = "arn:aws:iam::1:role/r", Rules = [new ReplicationRule()] }, "token");

        Assert.Equal("token", sent!.Token);
    }

    [Theory]
    [InlineData(true, "Requester")]
    [InlineData(false, "BucketOwner")]
    public async Task SetRequesterPaysAsync_Enabled_SendsThePayer(bool enabled, string payer)
    {
        PutBucketRequestPaymentRequest? sent = null;
        _sdk.Setup(s => s.PutBucketRequestPaymentAsync(It.IsAny<PutBucketRequestPaymentRequest>(),
                CancellationToken.None))
            .Callback<PutBucketRequestPaymentRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketRequestPaymentResponse());

        await _client.SetRequesterPaysAsync(_faker.BucketName(), enabled);

        Assert.Equal(payer, sent!.RequestPaymentConfiguration.Payer);
    }

    [Fact]
    public async Task SetTransferAccelerationAsync_Off_SendsSuspended()
    {
        PutBucketAccelerateConfigurationRequest? sent = null;
        _sdk.Setup(s => s.PutBucketAccelerateConfigurationAsync(It.IsAny<PutBucketAccelerateConfigurationRequest>(),
                CancellationToken.None))
            .Callback<PutBucketAccelerateConfigurationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutBucketAccelerateConfigurationResponse());

        await _client.SetTransferAccelerationAsync(_faker.BucketName(), false);

        Assert.Equal(BucketAccelerateStatus.Suspended, sent!.AccelerateConfiguration.Status);
    }

    [Fact]
    public async Task GetObjectLockAsync_NotConfigured_ReturnsNull()
    {
        _sdk.Setup(s => s.GetObjectLockConfigurationAsync(It.IsAny<GetObjectLockConfigurationRequest>(),
                CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "ObjectLockConfigurationNotFoundError",
            });

        Assert.Null(await _client.GetObjectLockAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task SetObjectLockAsync_Token_SendsIt()
    {
        PutObjectLockConfigurationRequest? sent = null;
        _sdk.Setup(s => s.PutObjectLockConfigurationAsync(It.IsAny<PutObjectLockConfigurationRequest>(),
                CancellationToken.None))
            .Callback<PutObjectLockConfigurationRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectLockConfigurationResponse());

        await _client.SetObjectLockAsync(_faker.BucketName(),
            new ObjectLockConfiguration { ObjectLockEnabled = ObjectLockEnabled.Enabled }, "token");

        Assert.Equal("token", sent!.Token);
    }

    [Fact]
    public async Task GetEncryptionAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetBucketEncryptionAsync(It.IsAny<GetBucketEncryptionRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("denied") { StatusCode = HttpStatusCode.Forbidden, ErrorCode = "AccessDenied" });

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetEncryptionAsync(_faker.BucketName()));
    }

    [Fact]
    public async Task GetTagsAsync_CancelledToken_ThrowsWithoutCallingAws()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetTagsAsync(_faker.BucketName(), new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }
}
