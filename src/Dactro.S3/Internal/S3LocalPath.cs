namespace Dactro.S3.Internal;

/// <summary>
/// Turns an object key into a file path that stays inside a local directory.
/// </summary>
internal static class S3LocalPath
{
    // Keys are written by whoever can write to the bucket. A key such as "../../.bashrc" must never reach a file
    // outside the directory the caller chose.
    internal static string ToFilePath(string root, string relativeKey)
    {
        var relative = relativeKey.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var filePath = Path.GetFullPath(Path.Combine(root, relative));
        var rootWithSeparator = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        if (!filePath.StartsWith(rootWithSeparator, OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"The key '{relativeKey}' points outside the target directory, so it was not downloaded.");
        return filePath;
    }
}
