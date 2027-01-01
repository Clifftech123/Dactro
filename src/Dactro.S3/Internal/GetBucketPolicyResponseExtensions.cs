using System.Xml;
using System.Xml.Linq;
using Amazon.Runtime;

namespace Dactro.S3.Internal;

/// <summary>
/// Reads the policy from the AWS SDK's <see cref="GetBucketPolicyResponse"/>.
/// </summary>
internal static class GetBucketPolicyResponseExtensions
{
    // The SDK does not throw when GET Bucket policy fails: it returns the error document as the policy. A bucket with
    // no policy answers NoSuchBucketPolicy, which means none; any other error is thrown as AWS sent it.
    internal static string? ToPolicy(this GetBucketPolicyResponse response)
    {
        if (response.HttpStatusCode is >= HttpStatusCode.OK and < HttpStatusCode.MultipleChoices)
            return response.Policy;

        XElement? error = null;
        try
        {
            // An error document never has a DTD; refusing one rules out entity expansion from a rogue endpoint.
            using var reader = XmlReader.Create(new StringReader(response.Policy ?? ""),
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            error = XDocument.Load(reader).Root;
        }
        catch (XmlException)
        {
        }
        var code = error?.Element("Code")?.Value;
        if (code == "NoSuchBucketPolicy")
            return null;
        var errorType = (int)response.HttpStatusCode >= 500 ? ErrorType.Receiver : ErrorType.Sender;
        throw new AwsServiceException(new AmazonS3Exception(
            error?.Element("Message")?.Value ?? "GET Bucket policy failed.", errorType, code,
            error?.Element("RequestId")?.Value ?? response.ResponseMetadata?.RequestId, response.HttpStatusCode));
    }
}
