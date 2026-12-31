# Dactro.Core

The foundation of every Dactro package. It registers Dactro in your application, holds the settings all AWS clients share and defines the error Dactro packages throw.

You install a service package, such as `Dactro.S3`, and Core comes with it.

## Install

```sh
dotnet add package Dactro.Core
```

## Register

```csharp
builder.Services.AddDactro(builder.Configuration)
    .AddS3()
    .AddSQS();
```

## Shared settings

Every AWS client Dactro creates uses the `Dactro` section of your configuration. Leave out a setting and the AWS SDK finds it the usual way: environment variables, your AWS profile or the machine the application runs on.

```json
{
  "Dactro": {
    "Region": "eu-west-1",
    "Retry": {
      "MaxErrorRetry": 3,
      "Mode": "Standard"
    }
  }
}
```

| Setting | What it does |
| --- | --- |
| `Region` | The AWS Region the clients call, such as `eu-west-1` |
| `ServiceUrl` | An endpoint that replaces AWS, such as a local emulator. HTTPS, or HTTP on your own machine |
| `Retry:MaxErrorRetry` | How many times a failed request is retried, from 0 to 10. 0 turns retries off |
| `Retry:Mode` | `Standard` or `Adaptive` |

You can also set them in code. Code wins over configuration:

```csharp
builder.Services.AddDactro(builder.Configuration, options => options.Region = "af-south-1");
```

The settings are checked when your application starts, so a wrong Region or an unsafe service URL stops it before any request is sent.

Credentials never go in these settings. The AWS SDK finds them from your environment, your AWS profile or the role your application runs with.

## Errors

When AWS returns an error, Dactro packages throw `AwsServiceException`. It tells you what AWS said:

```csharp
try
{
    // call a Dactro client
}
catch (AwsServiceException error)
{
    Console.WriteLine($"{error.StatusCode} {error.ErrorCode}, request {error.RequestId}");
}
```

## Your own client

To register an AWS client that Dactro does not cover yet, with the shared settings applied:

```csharp
builder.Services.AddDactro(builder.Configuration)
    .AddAwsClient<IAmazonKinesis, AmazonKinesisConfig>(config => new AmazonKinesisClient(config));
```

A client you registered yourself before is always kept.
