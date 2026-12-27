using Amazon.DynamoDBv2;
using Amazon.S3;
using Amazon.SQS;
using Dactro;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

var builder = Host.CreateEmptyApplicationBuilder(null);
var queues = Mock.Of<IAmazonSQS>();
var tables = Mock.Of<IAmazonDynamoDB>();
var objects = Mock.Of<IAmazonS3>();
builder.Services.AddSingleton(queues);
builder.Services.AddSingleton(tables);
builder.Services.AddSingleton(objects);
builder.Services.AddDactro(builder.Configuration).AddSQS().AddDynamoDB().AddS3();

using var host = builder.Build();
if (host.Services.GetRequiredService<IAmazonSQS>() != queues ||
    host.Services.GetRequiredService<IAmazonDynamoDB>() != tables ||
    host.Services.GetRequiredService<IAmazonS3>() != objects)
    throw new InvalidOperationException("Unexpected client.");
Console.WriteLine("Dactro verified SQS, DynamoDB and S3 registrations offline.");
