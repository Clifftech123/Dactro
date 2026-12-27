using Amazon.S3;
using Amazon.DynamoDBv2;
using Amazon.SQS;
using Amazon.SimpleNotificationService;
using Amazon.EventBridge;
using Amazon.CognitoIdentityProvider;
using Amazon.SimpleEmailV2;
using Amazon.SecretsManager;
using Amazon.SimpleSystemsManagement;
using Amazon.Lambda;
using Dactro;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

public class ModuleTests
{
    [Fact]
    public void FullRegistrationIsLazyAndIdempotent()
    {
        var host = Host.CreateEmptyApplicationBuilder(null);
        host.Services.AddDactro(host.Configuration).AddAllAwsServices().AddAllAwsServices();
        Type[] clients = [
            typeof(IAmazonS3),
            typeof(IAmazonDynamoDB),
            typeof(IAmazonSQS),
            typeof(IAmazonSimpleNotificationService),
            typeof(IAmazonEventBridge),
            typeof(IAmazonCognitoIdentityProvider),
            typeof(IAmazonSimpleEmailServiceV2),
            typeof(IAmazonSecretsManager),
            typeof(IAmazonSimpleSystemsManagement),
            typeof(IAmazonLambda),
        ];
        foreach (var type in clients)
        {
            var service = Assert.Single(host.Services, d => d.ServiceType == type);
            Assert.Equal(ServiceLifetime.Singleton, service.Lifetime);
            Assert.NotNull(service.ImplementationFactory);
        }
    }

    [Fact]
    public void SelectiveRegistrationPreservesCustomClients()
    {
        var host = Host.CreateEmptyApplicationBuilder(null);
        var queue = Mock.Of<IAmazonSQS>();
        host.Services.AddSingleton(queue);
        host.Services.AddDactro(host.Configuration).AddSQS().AddDynamoDB();
        using var app = host.Build();
        Assert.Same(queue, app.Services.GetRequiredService<IAmazonSQS>());
        Assert.Null(app.Services.GetService<IAmazonS3>());
    }
}
