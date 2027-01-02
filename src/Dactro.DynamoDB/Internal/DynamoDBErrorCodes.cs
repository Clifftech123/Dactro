namespace Dactro.DynamoDB.Internal;

/// <summary>
/// The DynamoDB error codes that mean something is not there, which some operations turn into <c>null</c> or nothing.
/// </summary>
internal static class DynamoDBErrorCodes
{
    internal const string ResourceNotFound = "ResourceNotFoundException";
    internal const string BackupNotFound = "BackupNotFoundException";
    internal const string PolicyNotFound = "PolicyNotFoundException";
}
