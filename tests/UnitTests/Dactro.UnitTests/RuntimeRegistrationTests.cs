using Amazon.CognitoIdentityProvider;
using Amazon.DynamoDBv2;
using Amazon.EventBridge;
using Amazon.Lambda;
using Amazon.S3;
using Amazon.SecretsManager;
using Amazon.SimpleEmailV2;
using Amazon.SimpleNotificationService;
using Amazon.SimpleSystemsManagement;
using Amazon.SQS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dactro.UnitTests;

public sealed class RuntimeRegistrationTests
{
    [Fact]
    public void AddAllAwsServices_CalledTwice_RegistersEachClientOnce()
    {
        var host = Host.CreateEmptyApplicationBuilder(null);

        host.Services.AddDactro(host.Configuration).AddAllAwsServices().AddAllAwsServices();

        Type[] clients =
        [
            typeof(IAmazonS3), typeof(IAmazonDynamoDB), typeof(IAmazonSQS),
            typeof(IAmazonSimpleNotificationService), typeof(IAmazonEventBridge),
            typeof(IAmazonCognitoIdentityProvider), typeof(IAmazonSimpleEmailServiceV2),
            typeof(IAmazonSecretsManager), typeof(IAmazonSimpleSystemsManagement), typeof(IAmazonLambda),
        ];
        foreach (var client in clients)
            Assert.Single(host.Services, d => d.ServiceType == client);
    }
}
