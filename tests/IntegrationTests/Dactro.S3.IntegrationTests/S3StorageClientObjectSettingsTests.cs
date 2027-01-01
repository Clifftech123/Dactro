using System.Net;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientObjectSettingsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task SetTagsAsync_Tags_ReplacesThemWithoutChangingTheObject()
    {
        var key = NewKey();
        var options = new S3UploadOptions();
        options.Tags["old"] = "1";
        var uploaded = await Client.UploadAsync(BucketName, key, Content("x"), options);

        await Client.SetTagsAsync(BucketName, key, new Dictionary<string, string> { ["team"] = "finance", ["tier"] = "2" });

        var tags = await Client.GetTagsAsync(BucketName, key);
        Assert.Equal(new Dictionary<string, string> { ["team"] = "finance", ["tier"] = "2" }, tags);
        Assert.Equal(uploaded.ETag, (await Client.GetPropertiesAsync(BucketName, key)).ETag);
    }

    [Fact]
    public async Task DeleteTagsAsync_TaggedObject_LeavesNoTags()
    {
        var key = NewKey();
        var options = new S3UploadOptions();
        options.Tags["team"] = "finance";
        await Client.UploadAsync(BucketName, key, Content("x"), options);

        await Client.DeleteTagsAsync(BucketName, key);

        Assert.Empty(await Client.GetTagsAsync(BucketName, key));
    }

    [Fact]
    public async Task SetTagsAsync_VersionId_TagsOnlyThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("1"));
        await Client.UploadAsync(BucketName, key, Content("2"));

        await Client.SetTagsAsync(BucketName, key, new Dictionary<string, string> { ["old"] = "yes" }, first.VersionId);

        Assert.Equal("yes", (await Client.GetTagsAsync(BucketName, key, first.VersionId))["old"]);
        Assert.Empty(await Client.GetTagsAsync(BucketName, key));
    }

    [Fact]
    public async Task GetTagsAsync_ObjectMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.GetTagsAsync(BucketName, NewKey()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task GetAccessControlListAsync_NewObject_GrantsTheOwnerFullControl()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var acl = await Client.GetAccessControlListAsync(BucketName, key);

        var grant = Assert.Single(acl.Grants);
        Assert.Equal(S3Permission.FULL_CONTROL, grant.Permission);
        Assert.Equal(acl.Owner.Id, grant.Grantee.CanonicalUser);
    }

    [Fact]
    public async Task SetAccessControlListAsync_BucketWithAclsOff_ThrowsAccessControlListNotSupported()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.SetAccessControlListAsync(BucketName, key, S3CannedACL.BucketOwnerFullControl));

        Assert.Equal("AccessControlListNotSupported", error.ErrorCode);
    }

    [Fact]
    public async Task SetAccessControlListAsync_PublicReadOnBucketWithAcls_AddsTheAllUsersGrant()
    {
        var bucket = await CreateBucketAsync();
        await Sdk.PutBucketOwnershipControlsAsync(new PutBucketOwnershipControlsRequest
        {
            BucketName = bucket,
            OwnershipControls = new OwnershipControls
            {
                Rules = [new OwnershipControlsRule { ObjectOwnership = ObjectOwnership.BucketOwnerPreferred }],
            },
        });
        await Sdk.DeletePublicAccessBlockAsync(new DeletePublicAccessBlockRequest { BucketName = bucket });
        var key = NewKey();
        await Client.UploadAsync(bucket, key, Content("x"));

        await Client.SetAccessControlListAsync(bucket, key, S3CannedACL.PublicRead);

        var grants = (await Client.GetAccessControlListAsync(bucket, key)).Grants;
        Assert.Contains(grants, grant => grant.Permission == S3Permission.READ
            && grant.Grantee.URI == "http://acs.amazonaws.com/groups/global/AllUsers");
    }

    [Fact]
    public async Task SetLegalHoldAsync_On_BlocksDeletingTheVersionUntilTurnedOff()
    {
        var bucket = await CreateObjectLockBucketAsync();
        var key = NewKey();
        var uploaded = await Client.UploadAsync(bucket, key, Content("evidence"));
        Assert.False(await Client.GetLegalHoldAsync(bucket, key));

        await Client.SetLegalHoldAsync(bucket, key, true);

        Assert.True(await Client.GetLegalHoldAsync(bucket, key));
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DeleteAsync(bucket, key, new S3DeleteOptions { VersionId = uploaded.VersionId }));
        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        await Client.SetLegalHoldAsync(bucket, key, false);
        await Client.DeleteAsync(bucket, key, new S3DeleteOptions { VersionId = uploaded.VersionId });
    }

    [Fact]
    public async Task SetRetentionAsync_Governance_IsReturnedAndCanBeLiftedWithBypass()
    {
        var bucket = await CreateObjectLockBucketAsync();
        var key = NewKey();
        var uploaded = await Client.UploadAsync(bucket, key, Content("record"));
        Assert.Null(await Client.GetRetentionAsync(bucket, key));
        var until = DateTimeOffset.UtcNow.AddDays(1);
        var retention = new S3ObjectRetention(ObjectLockRetentionMode.Governance, until);

        await Client.SetRetentionAsync(bucket, key, retention);

        var read = await Client.GetRetentionAsync(bucket, key);
        Assert.Equal(ObjectLockRetentionMode.Governance, read!.Mode);
        Assert.Equal(until.ToUnixTimeSeconds(), read.RetainUntil.ToUnixTimeSeconds());
        await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DeleteAsync(bucket, key, new S3DeleteOptions { VersionId = uploaded.VersionId }));
        await Client.SetRetentionAsync(bucket, key,
            new S3ObjectRetention(ObjectLockRetentionMode.Governance, DateTimeOffset.UtcNow.AddSeconds(1)),
            bypassGovernanceRetention: true);
    }

    [Fact]
    public async Task GetLegalHoldAsync_BucketWithoutObjectLock_ThrowsBadRequest()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.GetLegalHoldAsync(BucketName, key));

        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
    }

    [Fact]
    public async Task SetAnnotationAsync_Payload_CanBeReadListedAndDeleted()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("photo"));
        var payload = Encoding.UTF8.GetBytes("{\"faces\":2}");

        await Client.SetAnnotationAsync(BucketName, key, "vision.faces", payload);
        await Client.SetAnnotationAsync(BucketName, key, "ocr.text", Encoding.UTF8.GetBytes("hello"));

        var annotation = await Client.GetAnnotationAsync(BucketName, key, "vision.faces");
        Assert.Equal(payload, annotation.Content);
        Assert.Equal("vision.faces", annotation.Name);
        var listed = await Client.GetAnnotationsAsync(BucketName, key, prefix: "vision.").ToListAsync();
        Assert.Equal(("vision.faces", (long)payload.Length), (Assert.Single(listed).Name, listed[0].Size));
        await Client.DeleteAnnotationAsync(BucketName, key, "vision.faces");
        Assert.Equal(["ocr.text"], await Client.GetAnnotationsAsync(BucketName, key).Select(a => a.Name).ToListAsync());
    }

    [Fact]
    public async Task GetAnnotationAsync_Missing_ThrowsNotFound()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.GetAnnotationAsync(BucketName, key, "missing"));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task UpdateEncryptionAsync_KmsKeyThatDoesNotExist_ThrowsWithTheKmsError()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));
        const string missingKey = "arn:aws:kms:us-east-1:000000000000:key/00000000-0000-0000-0000-000000000000";

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UpdateEncryptionAsync(BucketName, key, missingKey));

        Assert.Equal("KMS.NotFoundException", error.ErrorCode);
    }

    private async Task<string> CreateObjectLockBucketAsync()
    {
        var name = await CreateBucketAsync(objectLock: true);
        return name;
    }
}
