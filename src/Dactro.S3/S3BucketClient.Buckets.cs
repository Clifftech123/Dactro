namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task CreateAsync(string bucketName, S3CreateBucketOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.NewBucketName(bucketName);
        options ??= new S3CreateBucketOptions();
        S3ArgumentGuard.Tags(options.Tags, nameof(options), S3ArgumentGuard.MaxBucketTags);
        if (options.Namespace == BucketNamespace.AccountRegional
            && !bucketName.EndsWith("-an", StringComparison.Ordinal))
            throw new ArgumentException("A bucket in the account regional namespace has a name that ends with -an.",
                nameof(bucketName));
        cancellationToken.ThrowIfCancellationRequested();

        var request = PutBucketRequestMapper.ToPutBucketRequest(bucketName, options);
        await S3RequestExecutor.ExecuteAsync(() => _client.PutBucketAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> CreateIfNotExistsAsync(string bucketName, S3CreateBucketOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.NewBucketName(bucketName);
        // In us-east-1 creating a bucket you already own succeeds and resets its ACLs, so check first. The check lists
        // your own buckets rather than sending HEAD, which also succeeds on another account's bucket that grants you
        // access: treating that bucket as yours would write your data into it.
        await foreach (var bucket in GetBucketsAsync(bucketName, cancellationToken: cancellationToken)
                           .ConfigureAwait(false))
        {
            if (bucket.Name == bucketName)
                return false;
        }
        try
        {
            await CreateAsync(bucketName, options, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (AwsServiceException error) when (error.ErrorCode == "BucketAlreadyOwnedByYou")
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task CreateDirectoryBucketAsync(string bucketName, LocationType? locationType = null,
        CancellationToken cancellationToken = default)
    {
        var zoneId = S3ArgumentGuard.DirectoryBucketZoneId(bucketName);
        cancellationToken.ThrowIfCancellationRequested();

        var request = PutBucketRequestMapper.ToDirectoryBucketRequest(bucketName, zoneId,
            locationType ?? LocationType.AvailabilityZone);
        await S3RequestExecutor.ExecuteAsync(() => _client.PutBucketAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        try
        {
            await SendAsync(bucketName,
                () => _client.DeleteBucketAsync(new DeleteBucketRequest { BucketName = bucketName },
                    cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (AwsServiceException error) when (error.ErrorCode == "NoSuchBucket")
        {
        }
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        try
        {
            await SendAsync(bucketName,
                () => _client.HeadBucketAsync(new HeadBucketRequest { BucketName = bucketName }, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            return true;
        }
        // A HEAD error has no body, so 404 is all AWS says.
        catch (AwsServiceException error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<string> GetRegionAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.HeadBucketAsync(new HeadBucketRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return response.BucketRegion;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<S3BucketDetails> GetBucketsAsync(string? prefix = null, string? region = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Without a page size AWS returns at most 10,000 buckets and no token for the rest.
        var request = new ListBucketsRequest { Prefix = prefix, BucketRegion = region, MaxBuckets = 10_000 };
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListBucketsAsync(request, cancellationToken)).ConfigureAwait(false);
            foreach (var bucket in response.Buckets ?? [])
                yield return S3BucketDetailsMapper.ToS3BucketDetails(bucket);
            request.ContinuationToken = response.ContinuationToken;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<S3BucketDetails> GetDirectoryBucketsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new ListDirectoryBucketsRequest();
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListDirectoryBucketsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var bucket in response.Buckets ?? [])
                yield return S3BucketDetailsMapper.ToS3BucketDetails(bucket);
            request.ContinuationToken = response.ContinuationToken;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }
}
