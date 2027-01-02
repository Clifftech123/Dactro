using System.Net;
using Amazon.DynamoDBv2;

namespace Dactro.DynamoDB.UnitTests;

/// <summary>
/// Errors as the AWS SDK raises them for DynamoDB, with made-up messages.
/// </summary>
internal static class AwsErrors
{
    internal static AmazonDynamoDBException Of(string errorCode, HttpStatusCode status = HttpStatusCode.BadRequest) =>
        new($"{errorCode} (test)") { ErrorCode = errorCode, StatusCode = status };
}
