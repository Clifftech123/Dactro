namespace Dactro.DynamoDB;

/// <summary>
/// Options for <see cref="IDynamoDBTableClient.GetBackupsAsync"/>.
/// </summary>
public sealed class DynamoDBGetBackupsOptions
{
    /// <summary>
    /// Gets or sets the table whose backups to list. By default the backups of every table are listed.
    /// </summary>
    public string? TableName { get; set; }

    /// <summary>
    /// Gets or sets which backups to list: <see cref="BackupTypeFilter.USER"/> (the default, backups you made),
    /// <see cref="BackupTypeFilter.SYSTEM"/>, <see cref="BackupTypeFilter.AWS_BACKUP"/> or
    /// <see cref="BackupTypeFilter.ALL"/>.
    /// </summary>
    public BackupTypeFilter? BackupType { get; set; }

    /// <summary>
    /// Gets or sets the earliest creation time, inclusive.
    /// </summary>
    public DateTimeOffset? CreatedAfter { get; set; }

    /// <summary>
    /// Gets or sets the latest creation time, exclusive.
    /// </summary>
    public DateTimeOffset? CreatedBefore { get; set; }
}
