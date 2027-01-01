using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3BucketClientSettingsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task SetVersioningAsync_EnabledThenSuspended_IsReturned()
    {
        Assert.Equal(VersionStatus.Off, (await Buckets.GetVersioningAsync(BucketName)).Status);

        await Buckets.SetVersioningAsync(BucketName, new S3BucketVersioningConfig { Status = VersionStatus.Enabled });
        var enabled = (await Buckets.GetVersioningAsync(BucketName)).Status;
        await Buckets.SetVersioningAsync(BucketName, new S3BucketVersioningConfig { Status = VersionStatus.Suspended });

        Assert.Equal(VersionStatus.Enabled, enabled);
        Assert.Equal(VersionStatus.Suspended, (await Buckets.GetVersioningAsync(BucketName)).Status);
    }

    [Fact]
    public async Task SetTagsAsync_TagsThenEmpty_ReplacesThenDeletesThem()
    {
        Assert.Empty(await Buckets.GetTagsAsync(BucketName));

        await Buckets.SetTagsAsync(BucketName, new Dictionary<string, string> { ["team"] = "finance", ["env"] = "test" });
        var tags = await Buckets.GetTagsAsync(BucketName);
        await Buckets.SetTagsAsync(BucketName, new Dictionary<string, string>());

        Assert.Equal(new Dictionary<string, string> { ["team"] = "finance", ["env"] = "test" }, tags);
        Assert.Empty(await Buckets.GetTagsAsync(BucketName));
    }

    [Fact]
    public async Task SetPolicyAsync_Policy_CanBeReadCheckedAndDeleted()
    {
        Assert.Null(await Buckets.GetPolicyAsync(BucketName));
        Assert.False(await Buckets.IsPolicyPublicAsync(BucketName));
        var policy = """
            {"Version":"2012-10-17","Statement":[{"Sid":"DenyHttp","Effect":"Deny","Principal":"*",
            "Action":"s3:*","Resource":"arn:aws:s3:::BUCKET/*",
            "Condition":{"Bool":{"aws:SecureTransport":"false"}}}]}
            """.Replace("BUCKET", BucketName, StringComparison.Ordinal);

        await Buckets.SetPolicyAsync(BucketName, policy);

        Assert.Contains("DenyHttp", await Buckets.GetPolicyAsync(BucketName));
        Assert.False(await Buckets.IsPolicyPublicAsync(BucketName));
        await Buckets.DeletePolicyAsync(BucketName);
        Assert.Null(await Buckets.GetPolicyAsync(BucketName));
    }

    [Fact]
    public async Task GetPolicyAsync_MissingBucket_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Buckets.GetPolicyAsync(NewBucketName()));

        Assert.Equal((System.Net.HttpStatusCode.NotFound, "NoSuchBucket"), (error.StatusCode, error.ErrorCode));
        Assert.NotNull(error.RequestId);
    }

    [Fact]
    public async Task SetPolicyAsync_PublicPolicyWhileAccessIsBlocked_IsRejected()
    {
        var policy = """
            {"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":"*","Action":"s3:GetObject",
            "Resource":"arn:aws:s3:::BUCKET/*"}]}
            """.Replace("BUCKET", BucketName, StringComparison.Ordinal);

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Buckets.SetPolicyAsync(BucketName, policy));

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task SetCorsAsync_Rule_CanBeReadAndDeleted()
    {
        Assert.Null(await Buckets.GetCorsAsync(BucketName));
        var cors = new CORSConfiguration
        {
            Rules =
            [
                new CORSRule
                {
                    AllowedMethods = ["GET", "PUT"],
                    AllowedOrigins = ["https://app.example.com"],
                    AllowedHeaders = ["*"],
                    MaxAgeSeconds = 600,
                },
            ],
        };

        await Buckets.SetCorsAsync(BucketName, cors);

        var rule = Assert.Single((await Buckets.GetCorsAsync(BucketName))!.Rules);
        Assert.Equal(["https://app.example.com"], rule.AllowedOrigins);
        Assert.Equal(600, rule.MaxAgeSeconds);
        await Buckets.DeleteCorsAsync(BucketName);
        Assert.Null(await Buckets.GetCorsAsync(BucketName));
    }

    [Fact]
    public async Task SetLifecycleAsync_Rules_CanBeReadAndDeleted()
    {
        Assert.Null(await Buckets.GetLifecycleAsync(BucketName));
        var lifecycle = new S3BucketLifecycle(
        [
            new LifecycleRule
            {
                Id = "expire-logs",
                Status = LifecycleRuleStatus.Enabled,
                Filter = new LifecycleFilter { Prefix = "logs/" },
                Expiration = new LifecycleRuleExpiration { Days = 30 },
                Transitions = [new LifecycleTransition { Days = 7, StorageClass = S3StorageClass.StandardInfrequentAccess }],
            },
        ]);

        await Buckets.SetLifecycleAsync(BucketName, lifecycle);

        var rule = Assert.Single((await Buckets.GetLifecycleAsync(BucketName))!.Rules);
        Assert.Equal(("expire-logs", 30), (rule.Id, rule.Expiration.Days));
        await Buckets.DeleteLifecycleAsync(BucketName);
        Assert.Null(await Buckets.GetLifecycleAsync(BucketName));
    }

    [Fact]
    public async Task SetEncryptionAsync_BucketKey_IsReturnedAndDeleteResetsToSseS3()
    {
        Assert.Equal(ServerSideEncryptionMethod.AES256, (await Buckets.GetEncryptionAsync(BucketName))!
            .ServerSideEncryptionRules[0].ServerSideEncryptionByDefault.ServerSideEncryptionAlgorithm);
        var encryption = new ServerSideEncryptionConfiguration
        {
            ServerSideEncryptionRules =
            [
                new ServerSideEncryptionRule
                {
                    ServerSideEncryptionByDefault = new ServerSideEncryptionByDefault
                    {
                        ServerSideEncryptionAlgorithm = ServerSideEncryptionMethod.AES256,
                    },
                    BucketKeyEnabled = true,
                },
            ],
        };

        await Buckets.SetEncryptionAsync(BucketName, encryption);

        Assert.True((await Buckets.GetEncryptionAsync(BucketName))!.ServerSideEncryptionRules[0].BucketKeyEnabled);
        await Buckets.DeleteEncryptionAsync(BucketName);
        Assert.Equal(ServerSideEncryptionMethod.AES256, (await Buckets.GetEncryptionAsync(BucketName))!
            .ServerSideEncryptionRules[0].ServerSideEncryptionByDefault.ServerSideEncryptionAlgorithm);
    }

    [Fact]
    public async Task SetPublicAccessBlockAsync_Settings_ReplaceTheDefaultsAndDeleteTurnsThemOff()
    {
        Assert.True((await Buckets.GetPublicAccessBlockAsync(BucketName))!.BlockPublicAcls);

        await Buckets.SetPublicAccessBlockAsync(BucketName, new PublicAccessBlockConfiguration
        {
            BlockPublicAcls = true,
            IgnorePublicAcls = true,
            BlockPublicPolicy = false,
            RestrictPublicBuckets = false,
        });

        Assert.False((await Buckets.GetPublicAccessBlockAsync(BucketName))!.BlockPublicPolicy);
        await Buckets.DeletePublicAccessBlockAsync(BucketName);
        Assert.Null(await Buckets.GetPublicAccessBlockAsync(BucketName));
    }

    [Fact]
    public async Task SetObjectOwnershipAsync_ObjectWriter_TurnsOnAclsAndDeleteRemovesIt()
    {
        Assert.Equal(ObjectOwnership.BucketOwnerEnforced, await Buckets.GetObjectOwnershipAsync(BucketName));

        await Buckets.SetObjectOwnershipAsync(BucketName, ObjectOwnership.ObjectWriter);
        await Buckets.DeletePublicAccessBlockAsync(BucketName);
        await Buckets.SetAccessControlListAsync(BucketName, S3CannedACL.PublicRead);

        Assert.Equal(ObjectOwnership.ObjectWriter, await Buckets.GetObjectOwnershipAsync(BucketName));
        Assert.Contains((await Buckets.GetAccessControlListAsync(BucketName)).Grants,
            grant => grant.Permission == S3Permission.READ
                && grant.Grantee.URI == "http://acs.amazonaws.com/groups/global/AllUsers");
        await Buckets.DeleteObjectOwnershipAsync(BucketName);
        Assert.Null(await Buckets.GetObjectOwnershipAsync(BucketName));
    }

    [Fact]
    public async Task SetAccessControlListAsync_AclsOff_ThrowsAccessControlListNotSupported()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Buckets.SetAccessControlListAsync(BucketName, S3CannedACL.LogDeliveryWrite));

        Assert.Equal("AccessControlListNotSupported", error.ErrorCode);
    }

    [Fact]
    public async Task SetWebsiteAsync_IndexAndErrorDocuments_CanBeReadAndDeleted()
    {
        Assert.Null(await Buckets.GetWebsiteAsync(BucketName));

        await Buckets.SetWebsiteAsync(BucketName, new WebsiteConfiguration
        {
            IndexDocumentSuffix = "index.html",
            ErrorDocument = "404.html",
        });

        var website = await Buckets.GetWebsiteAsync(BucketName);
        Assert.Equal(("index.html", "404.html"), (website!.IndexDocumentSuffix, website.ErrorDocument));
        await Buckets.DeleteWebsiteAsync(BucketName);
        Assert.Null(await Buckets.GetWebsiteAsync(BucketName));
    }

    [Fact]
    public async Task SetLoggingAsync_TargetBucket_CanBeReadAndDeleted()
    {
        Assert.Null(await Buckets.GetLoggingAsync(BucketName));
        var target = await CreateBucketAsync();

        await Buckets.SetLoggingAsync(BucketName, new S3BucketLoggingConfig
        {
            TargetBucketName = target,
            TargetPrefix = "access/",
        });

        var logging = await Buckets.GetLoggingAsync(BucketName);
        Assert.Equal((target, "access/"), (logging!.TargetBucketName, logging.TargetPrefix));
        await Buckets.DeleteLoggingAsync(BucketName);
        Assert.Null(await Buckets.GetLoggingAsync(BucketName));
    }

    [Fact]
    public async Task SetNotificationsAsync_EventBridge_CanBeReadAndDeleted()
    {
        Assert.False((await Buckets.GetNotificationsAsync(BucketName)).EventBridgeEnabled);

        await Buckets.SetNotificationsAsync(BucketName, new S3BucketNotifications { EventBridgeEnabled = true });

        Assert.True((await Buckets.GetNotificationsAsync(BucketName)).EventBridgeEnabled);
        await Buckets.DeleteNotificationsAsync(BucketName);
        var notifications = await Buckets.GetNotificationsAsync(BucketName);
        Assert.False(notifications.EventBridgeEnabled);
        Assert.Empty(notifications.Queues);
    }

    [Fact]
    public async Task SetReplicationAsync_Rule_CanBeReadAndDeleted()
    {
        Assert.Null(await Buckets.GetReplicationAsync(BucketName));
        await EnableVersioningAsync();
        var destination = await CreateBucketAsync();
        await Buckets.SetVersioningAsync(destination, new S3BucketVersioningConfig { Status = VersionStatus.Enabled });

        await Buckets.SetReplicationAsync(BucketName, new ReplicationConfiguration
        {
            Role = "arn:aws:iam::000000000000:role/replication",
            Rules =
            [
                new ReplicationRule
                {
                    Id = "all",
                    Status = ReplicationRuleStatus.Enabled,
                    Priority = 1,
                    Filter = new ReplicationRuleFilter { Prefix = "" },
                    DeleteMarkerReplication = new DeleteMarkerReplication
                    {
                        Status = DeleteMarkerReplicationStatus.Disabled,
                    },
                    Destination = new ReplicationDestination { BucketArn = $"arn:aws:s3:::{destination}" },
                },
            ],
        });

        Assert.Equal("all", Assert.Single((await Buckets.GetReplicationAsync(BucketName))!.Rules).Id);
        await Buckets.DeleteReplicationAsync(BucketName);
        Assert.Null(await Buckets.GetReplicationAsync(BucketName));
    }

    [Fact]
    public async Task SetRequesterPaysAsync_OnThenOff_IsReturned()
    {
        Assert.False(await Buckets.GetRequesterPaysAsync(BucketName));

        await Buckets.SetRequesterPaysAsync(BucketName, true);
        var on = await Buckets.GetRequesterPaysAsync(BucketName);
        await Buckets.SetRequesterPaysAsync(BucketName, false);

        Assert.True(on);
        Assert.False(await Buckets.GetRequesterPaysAsync(BucketName));
    }

    [Fact]
    public async Task SetTransferAccelerationAsync_OnThenSuspended_IsReturned()
    {
        Assert.False(await Buckets.GetTransferAccelerationAsync(BucketName));

        await Buckets.SetTransferAccelerationAsync(BucketName, true);
        var on = await Buckets.GetTransferAccelerationAsync(BucketName);
        await Buckets.SetTransferAccelerationAsync(BucketName, false);

        Assert.True(on);
        Assert.False(await Buckets.GetTransferAccelerationAsync(BucketName));
    }

    [Fact]
    public async Task SetDefaultStorageClassAsync_IntelligentTiering_IsReturned()
    {
        Assert.Equal(BucketDefaultStorageClass.STANDARD, await Buckets.GetDefaultStorageClassAsync(BucketName));

        await Buckets.SetDefaultStorageClassAsync(BucketName, BucketDefaultStorageClass.INTELLIGENT_TIERING);

        Assert.Equal(BucketDefaultStorageClass.INTELLIGENT_TIERING, await Buckets.GetDefaultStorageClassAsync(BucketName));
    }

    [Fact]
    public async Task SetAbacAsync_On_IsReturned()
    {
        Assert.False(await Buckets.GetAbacAsync(BucketName));

        await Buckets.SetAbacAsync(BucketName, true);

        Assert.True(await Buckets.GetAbacAsync(BucketName));
    }

    [Fact]
    public async Task SetObjectLockAsync_DefaultRetention_AppliesToNewObjects()
    {
        var bucket = await CreateBucketAsync(objectLock: true);

        await Buckets.SetObjectLockAsync(bucket, new ObjectLockConfiguration
        {
            ObjectLockEnabled = ObjectLockEnabled.Enabled,
            Rule = new ObjectLockRule
            {
                DefaultRetention = new DefaultRetention { Mode = ObjectLockRetentionMode.Governance, Days = 1 },
            },
        });

        var retention = (await Buckets.GetObjectLockAsync(bucket))!.Rule.DefaultRetention;
        Assert.Equal((ObjectLockRetentionMode.Governance, 1), (retention.Mode, retention.Days));
        var key = NewKey();
        await Client.UploadAsync(bucket, key, Content("x"));
        Assert.Equal(ObjectLockRetentionMode.Governance, (await Client.GetRetentionAsync(bucket, key))!.Mode);
    }

    [Fact]
    public async Task GetObjectLockAsync_BucketWithoutObjectLock_ReturnsNull()
    {
        Assert.Null(await Buckets.GetObjectLockAsync(BucketName));
    }
}
