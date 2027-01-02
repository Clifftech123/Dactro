namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string resourceArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        var tags = new Dictionary<string, string>();
        await foreach (var tag in DynamoDBPager.ReadAllAsync(
                           (token, cancel) => _client.ListTagsOfResourceAsync(
                               new ListTagsOfResourceRequest { ResourceArn = resourceArn, NextToken = token }, cancel),
                           page => page.Tags, page => page.NextToken, cancellationToken).ConfigureAwait(false))
            tags[tag.Key] = tag.Value;
        return tags;
    }

    /// <inheritdoc />
    public async Task AddTagsAsync(string resourceArn, IDictionary<string, string> tags,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        DynamoDBArgumentGuard.Tags(tags, nameof(tags));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new TagResourceRequest
        {
            ResourceArn = resourceArn,
            Tags = tags.Select(tag => new Tag { Key = tag.Key, Value = tag.Value ?? "" }).ToList(),
        };
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.TagResourceAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RemoveTagsAsync(string resourceArn, IEnumerable<string> tagKeys,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        ArgumentNullException.ThrowIfNull(tagKeys);
        var keys = tagKeys.ToList();
        if (keys.Count == 0 || keys.Any(string.IsNullOrEmpty))
            throw new ArgumentException("Give at least one tag key, and no empty keys.", nameof(tagKeys));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UntagResourceRequest { ResourceArn = resourceArn, TagKeys = keys };
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.UntagResourceAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
