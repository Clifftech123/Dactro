using System.Net;
using Amazon.Runtime;

namespace Dactro;

/// <summary>
/// The exception Dactro packages throw when an AWS service returns an error.
/// </summary>
/// <remarks>
/// The original <see cref="AmazonServiceException"/> is kept as the <see cref="Exception.InnerException"/>.
/// </remarks>
public class AwsServiceException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AwsServiceException"/> class.
    /// </summary>
    public AwsServiceException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AwsServiceException"/> class with a message.
    /// </summary>
    /// <param name="message">
    /// The message that describes the error.
    /// </param>
    public AwsServiceException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AwsServiceException"/> class with a message and the
    /// exception that caused it.
    /// </summary>
    /// <param name="message">
    /// The message that describes the error.
    /// </param>
    /// <param name="innerException">
    /// The exception that caused this one.
    /// </param>
    public AwsServiceException(string message, Exception innerException) : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AwsServiceException"/> class from the error an AWS service
    /// returned.
    /// </summary>
    /// <param name="innerException">
    /// The <see cref="AmazonServiceException"/> the AWS SDK threw.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="innerException"/> is <c>null</c>.
    /// </exception>
    public AwsServiceException(AmazonServiceException innerException)
        : base(CreateMessage(innerException), innerException)
    {
        StatusCode = innerException.StatusCode;
        ErrorCode = innerException.ErrorCode;
        RequestId = innerException.RequestId;
    }

    /// <summary>
    /// Gets the HTTP status code AWS returned, such as <see cref="HttpStatusCode.NotFound"/>.
    /// </summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    /// Gets the error code AWS returned, such as <c>NoSuchBucket</c>.
    /// </summary>
    public string? ErrorCode { get; }

    /// <summary>
    /// Gets the ID AWS gave the request. AWS Support asks for it.
    /// </summary>
    public string? RequestId { get; }

    private static string CreateMessage(AmazonServiceException innerException)
    {
        ArgumentNullException.ThrowIfNull(innerException);
        var code = string.IsNullOrEmpty(innerException.ErrorCode) ? "" : $" {innerException.ErrorCode}";
        return $"AWS returned {(int)innerException.StatusCode}{code}: {innerException.Message}";
    }
}
