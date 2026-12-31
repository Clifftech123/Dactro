using System.Net;
using Amazon.Runtime;
using Bogus;

namespace Dactro.Core.UnitTests.Errors;

public sealed class AwsServiceExceptionTests
{
    private readonly Faker _faker = new() { Random = new Randomizer(20261231) };

    [Fact]
    public void Constructor_AwsError_CarriesStatusCodeErrorCodeAndRequestId()
    {
        var requestId = _faker.Random.Guid().ToString();
        var message = _faker.Lorem.Sentence();
        var error = new AmazonServiceException(message, null, ErrorType.Sender, "NoSuchBucket", requestId,
            HttpStatusCode.NotFound);

        var exception = new AwsServiceException(error);

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
        Assert.Equal("NoSuchBucket", exception.ErrorCode);
        Assert.Equal(requestId, exception.RequestId);
        Assert.Equal($"AWS returned 404 NoSuchBucket: {message}", exception.Message);
        Assert.Same(error, exception.InnerException);
    }

    [Fact]
    public void Constructor_NoErrorCode_LeavesItOutOfMessage()
    {
        var error = new AmazonServiceException("Slow down", null, ErrorType.Unknown, null, null,
            HttpStatusCode.ServiceUnavailable);

        Assert.Equal("AWS returned 503: Slow down", new AwsServiceException(error).Message);
    }

    [Fact]
    public void Constructor_NullError_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => new AwsServiceException((AmazonServiceException)null!));
}
