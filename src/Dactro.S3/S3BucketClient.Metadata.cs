namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    private const string MetadataConfigurationNotFound = "MetadataConfigurationNotFound";

    /// <inheritdoc />
    public Task CreateMetadataConfigurationAsync(string bucketName, MetadataConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.JournalTableConfiguration is null)
            throw new ArgumentException("A metadata configuration needs a journal table.", nameof(configuration));
        return SendAsync(bucketName, () => _client.CreateBucketMetadataConfigurationAsync(
            new CreateBucketMetadataConfigurationRequest
            {
                BucketName = bucketName,
                MetadataConfiguration = configuration,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<MetadataConfigurationResult?> GetMetadataConfigurationAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName, () => _client.GetBucketMetadataConfigurationAsync(
            new GetBucketMetadataConfigurationRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken, MetadataConfigurationNotFound).ConfigureAwait(false);
        return response?.GetBucketMetadataConfigurationResult?.MetadataConfigurationResult;
    }

    /// <inheritdoc />
    public async Task DeleteMetadataConfigurationAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await SendAsync(bucketName, () => _client.DeleteBucketMetadataConfigurationAsync(
                new DeleteBucketMetadataConfigurationRequest { BucketName = bucketName }, cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }
        catch (AwsServiceException error) when (error.ErrorCode == MetadataConfigurationNotFound)
        {
        }
    }

    /// <inheritdoc />
    public Task UpdateMetadataInventoryTableAsync(string bucketName,
        InventoryTableConfigurationUpdates inventoryTable, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inventoryTable);
        return SendAsync(bucketName, () => _client.UpdateBucketMetadataInventoryTableConfigurationAsync(
            new UpdateBucketMetadataInventoryTableConfigurationRequest
            {
                BucketName = bucketName,
                InventoryTableConfiguration = inventoryTable,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateMetadataJournalTableAsync(string bucketName, JournalTableConfigurationUpdates journalTable,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(journalTable);
        return SendAsync(bucketName, () => _client.UpdateBucketMetadataJournalTableConfigurationAsync(
            new UpdateBucketMetadataJournalTableConfigurationRequest
            {
                BucketName = bucketName,
                JournalTableConfiguration = journalTable,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateMetadataAnnotationTableAsync(string bucketName,
        AnnotationTableConfigurationUpdates annotationTable, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(annotationTable);
        return SendAsync(bucketName, () => _client.UpdateBucketMetadataAnnotationTableConfigurationAsync(
            new UpdateBucketMetadataAnnotationTableConfigurationRequest
            {
                BucketName = bucketName,
                AnnotationTableConfiguration = annotationTable,
            }, cancellationToken), cancellationToken);
    }
}
