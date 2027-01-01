namespace Dactro.S3;

/// <summary>
/// A presigned HTML form upload: the URL to post to and the form fields to send with the file.
/// </summary>
/// <param name="Url">
/// The URL the form posts to.
/// </param>
/// <param name="Fields">
/// The form fields to send, in any order, before the <c>file</c> field, which must be last.
/// </param>
public sealed record S3PresignedPost(Uri Url, IReadOnlyDictionary<string, string> Fields);
