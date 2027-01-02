# HealthChecks

![GitHub](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)
![GitHub top language](https://img.shields.io/github/languages/top/dailydevops/healthchecks?logo=github)
![GitHub repo size](https://img.shields.io/github/repo-size/dailydevops/healthchecks?logo=github)
[![GitHub Pipeline CI](https://github.com/dailydevops/healthchecks/actions/workflows/cicd.yml/badge.svg?branch=main&event=push)](https://github.com/dailydevops/healthchecks/actions/workflows/cicd.yml)

[![CodeFactor](https://www.codefactor.io/repository/github/dailydevops/healthchecks/badge)](https://www.codefactor.io/repository/github/dailydevops/healthchecks)
[![codecov](https://codecov.io/gh/dailydevops/healthchecks/graph/badge.svg?token=IHV7ZTYZLY)](https://codecov.io/gh/dailydevops/healthchecks)
[![Contributors](https://img.shields.io/github/contributors/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/graphs/contributors)

This is a mono repository for several NuGet packages based on the [Microsoft.Extensions.Diagnostics.HealthChecks](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.HealthChecks) package. The main goal of this repository is to provide a set of health checks for different services and frameworks, which are fully configurable either via code or configuration.

This repository has a sister project, [NetEvolve.HealthPublishers](https://github.com/dailydevops/healthpublishers), which provides `IHealthCheckPublisher` implementations to publish the resulting health reports to external systems (observability, chatops, incident management, and messaging sinks).

## Overview

Each package lives in `src/NetEvolve.HealthChecks.<Service>/`, targets exactly one service or client library, and follows the same shape: an options class, a configuration binder with validation, the `IHealthCheck` implementation, and an `Add<Service>` extension on `IHealthChecksBuilder`. The registration boilerplate is produced by a Roslyn source generator. All packages target `net10.0` and `net11.0`.

### Why choose NetEvolve.HealthChecks over [AspNetCore.Diagnostics.HealthChecks](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks)?

- **Actively maintained**: We are committed to keeping this project up-to-date with the latest .NET versions and best practices.
- **Configurable everywhere**: Tune health checks from `Program.cs`, `appsettings.json`, or any configuration provider.
- **Client choice**: Alternative implementations let you stay aligned with the client libraries you already use.
- **Forward-looking defaults**: Practical performance optimizations without sacrificing clarity or configurability.

## Features

- Configure every health check from code, `appsettings.json`, or any other configuration provider.
- Match your existing dependencies with alternative client implementations, for example `MySql.Data` or `MySqlConnector`.
- Cover databases, messaging, storage, identity, and cloud services.
- Report slow answers as `Degraded` and failures with the configured failure status.
- Register several instances of the same health check under different names.
- Filter and group health checks by their default and custom tags.

## Getting Started

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 10.0 or higher to use the packages, 11.0 to build this repository
- [Git](https://git-scm.com/) for version control
- A container runtime, only for the integration tests

### Installation

Install the package of the service that you want to check, for example:

```powershell
dotnet add package NetEvolve.HealthChecks.SqlServer
```

To work on the repository itself:

```bash
git clone https://github.com/dailydevops/healthchecks.git
cd healthchecks
dotnet restore HealthChecks.slnx
dotnet build HealthChecks.slnx
```

### Quickstart (ASP.NET Core minimal API)

1. Install a package, for example `NetEvolve.HealthChecks.SqlServer`.
2. Register the health check and map the endpoint:

    ```csharp
    var builder = WebApplication.CreateBuilder(args);

    builder.Services
        .AddHealthChecks()
        .AddSqlServer(
            "sqlserver",
            options => options.ConnectionString = connectionString // your connection string
        );

    var app = builder.Build();

    app.MapHealthChecks("/health");

    app.Run();
    ```

3. Configure via `appsettings.json` (optional, configuration-based variant)

    ```json
    {
    "HealthChecks": {
        "SqlServer": {
        "sqlserver": {
            "ConnectionString": "Server=tcp:localhost,1433;Database=master;User ID=sa;Password=Pass@word1;Encrypt=False",
            "Timeout": "500" // optional, default is 100 milliseconds
        }
        }
    }
    }
    ```

Use any other service-specific package the same way—swap `AddSqlServer` with the corresponding extension.

### Configuration

#### Timeout and upper limit

Every health check has the option `Timeout`, in milliseconds. It decides how a successful answer is reported, it does not end the check.

- An answer within `Timeout` is `Healthy`, a later one is `Degraded`.
- After 30 seconds, or after `Timeout` if that is longer, the check stops waiting and returns the configured failure status, which is `Unhealthy` by default. The description names the limit that was reached.
- With `Timeout` set to `-1`, every successful answer is `Healthy` and this limit does not apply.

Some health checks give up earlier, for example because of the connection timeout of a database driver. For a shorter limit, set the `Timeout` of the `HealthCheckRegistration`.

## Development

### Building

```bash
dotnet build HealthChecks.slnx
```

### Running Tests

The tests use [TUnit](https://tunit.dev/) on Microsoft.Testing.Platform. The integration tests require a container runtime.

```bash
# Run all tests
dotnet test --solution HealthChecks.slnx

# Run one test project for one target framework
dotnet test --project tests/NetEvolve.HealthChecks.Tests.Unit/NetEvolve.HealthChecks.Tests.Unit.csproj -f net10.0
```

### Code Formatting

```bash
csharpier format .
```

### Project Structure

```txt
src/          # One project per NuGet package, plus the source generator
tests/        # Unit, integration, and architecture tests
scripts/      # Maintenance scripts
templates/    # README templates
```

## Architecture

- **One package per service**: consumers only pull in the client libraries they use.
- **Named options**: every registration has its own configuration below `HealthChecks:<Service>:<name>`.
- **Source generation**: the generator creates the shared registration code.
- **Enforced conventions**: architecture tests verify naming and layering across all packages.

## Projects

The following table lists all currently available NuGet packages. For more details about the packages, please visit the corresponding NuGet page.

<!-- packages:start -->
| Package Name | NuGet Link      |
|:-------------|:---------------:|
| [NetEvolve.HealthChecks](https://www.nuget.org/packages/NetEvolve.HealthChecks/) <br/><small>Contains general application HealthChecks.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks/#readme-body-tab) |
| [NetEvolve.HealthChecks.Abstractions](https://www.nuget.org/packages/NetEvolve.HealthChecks.Abstractions/) ❌ **DEPRECATED**<br/><small>Contains abstract implementations for the `NetEvolve.HealthChecks`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Abstractions?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Abstractions/#readme-body-tab) |
| [NetEvolve.HealthChecks.Apache.ActiveMq](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/) <br/><small>Contains HealthChecks for Apache ActiveMq, based on the NuGet package `Apache.NMS.ActiveMQ`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.ActiveMq?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/#readme-body-tab) |
| [NetEvolve.HealthChecks.Apache.Kafka](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/) <br/><small>Contains HealthChecks for Apache Kafka, based on the NuGet package `Confluent.Kafka`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Kafka?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/#readme-body-tab) |
| [NetEvolve.HealthChecks.Apache.Pulsar](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/) <br/><small>Contains HealthChecks for Pulsar, based on the nuget package `DotPulsar`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Pulsar?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/#readme-body-tab) |
| [NetEvolve.HealthChecks.Apache.RocketMQ](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/) <br/><small>Contains HealthChecks for Apache RocketMQ, based on the NuGet package `RocketMQ.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.RocketMQ?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/#readme-body-tab) |
| [NetEvolve.HealthChecks.Apache.Solr](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/) <br/><small>Contains HealthChecks for Apache Solr, based on the NuGet package `SolrNet.Core`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Solr?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/#readme-body-tab) |
| [NetEvolve.HealthChecks.ArangoDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.ArangoDb/) <br/><small>Contains HealthChecks for ArangoDb, based on the nuget package `ArangoDBNetStandard`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.ArangoDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.ArangoDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/) <br/><small>Contains HealthChecks for various AWS services.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.CloudWatch](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/) <br/><small>Contains HealthChecks for AWS CloudWatch.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.CloudWatch?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.DynamoDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/) <br/><small>Contains HealthChecks for AWS DynamoDB.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.DynamoDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.EC2](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/) <br/><small>Contains HealthChecks for AWS Elastic Compute Cloud (EC2).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.EC2?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.Kinesis](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.Kinesis/) <br/><small>Contains HealthChecks for Amazon Kinesis Data Streams.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.Kinesis?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.Kinesis/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.KMS](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/) <br/><small>Contains HealthChecks for AWS Key Management Service (KMS).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.KMS?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.S3](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.S3/) <br/><small>Contains HealthChecks for AWS Simple Storage Service (S3).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.S3?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.S3/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.SecretsManager](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SecretsManager/) <br/><small>Contains HealthChecks for AWS Secrets Manager.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SecretsManager?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SecretsManager/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.SNS](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/) <br/><small>Contains HealthChecks for AWS Simple Notification Service (SNS).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SNS?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.SQS](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SQS/) <br/><small>Contains HealthChecks for AWS Simple Queue Service (SQS).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SQS?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SQS/#readme-body-tab) |
| [NetEvolve.HealthChecks.AWS.SystemsManager](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/) <br/><small>Contains HealthChecks for AWS Systems Manager Parameter Store.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SystemsManager?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) <br/><small>Contains HealthChecks for various Azure services.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.AppConfiguration](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) <br/><small>Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.AppConfiguration?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.ApplicationInsights](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) <br/><small>Contains HealthChecks for Azure Application Insights.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Blobs](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) <br/><small>Contains HealthChecks for Azure Blob Storage.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Blobs?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.CosmosDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/) <br/><small>Contains HealthChecks for Azure Cosmos DB.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.CosmosDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.DigitalTwin](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/) <br/><small>Contains HealthChecks for Azure Digital Twins.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.DigitalTwin?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.EventHubs](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.EventHubs/) <br/><small>Contains HealthChecks for Azure Event Hubs.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.EventHubs?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.EventHubs/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Files](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/) <br/><small>Contains HealthChecks for Azure Files.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Files?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.IotHub](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/) <br/><small>Contains HealthChecks for Azure IoT Hub.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.IotHub?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.KeyVault](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/) <br/><small>Contains HealthChecks for Azure Key Vault.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.KeyVault?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Kusto](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Kusto/) <br/><small>Contains HealthChecks for Azure Kusto.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Kusto?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Kusto/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Queues](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/) <br/><small>Contains HealthChecks for Azure Queue Storage.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Queues?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Search](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/) <br/><small>Contains HealthChecks for Azure AI Search.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Search?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.ServiceBus](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ServiceBus/) <br/><small>Contains HealthChecks for Azure Service Bus.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ServiceBus?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ServiceBus/#readme-body-tab) |
| [NetEvolve.HealthChecks.Azure.Tables](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Tables/) <br/><small>Contains HealthChecks for Azure Table Storage.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Tables?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Tables/#readme-body-tab) |
| [NetEvolve.HealthChecks.Cassandra](https://www.nuget.org/packages/NetEvolve.HealthChecks.Cassandra/) <br/><small>Contains HealthChecks for Cassandra, based on the nuget package `CassandraCSharpDriver`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Cassandra?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Cassandra/#readme-body-tab) |
| [NetEvolve.HealthChecks.ClickHouse](https://www.nuget.org/packages/NetEvolve.HealthChecks.ClickHouse/) <br/><small>Contains HealthChecks for ClickHouse, based on the nuget package `ClickHouse.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.ClickHouse?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.ClickHouse/#readme-body-tab) |
| [NetEvolve.HealthChecks.CockroachDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.CockroachDb/) <br/><small>Contains HealthChecks for CockroachDb, based on the nuget package `Npgsql`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.CockroachDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.CockroachDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Consul](https://www.nuget.org/packages/NetEvolve.HealthChecks.Consul/) <br/><small>Contains HealthChecks for HashiCorp Consul, based on the nuget package `Consul`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Consul?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Consul/#readme-body-tab) |
| [NetEvolve.HealthChecks.Couchbase](https://www.nuget.org/packages/NetEvolve.HealthChecks.Couchbase/) <br/><small>Contains HealthChecks for Couchbase, based on the nuget package `CouchbaseNetClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Couchbase?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Couchbase/#readme-body-tab) |
| [NetEvolve.HealthChecks.CouchDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.CouchDb/) <br/><small>Contains HealthChecks for CouchDb, based on the nuget package `CouchDB.NET`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.CouchDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.CouchDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Dapr](https://www.nuget.org/packages/NetEvolve.HealthChecks.Dapr/) <br/><small>Contains HealthChecks for Dapr, based on the nuget package `Dapr.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Dapr?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Dapr/#readme-body-tab) |
| [NetEvolve.HealthChecks.DB2](https://www.nuget.org/packages/NetEvolve.HealthChecks.DB2/) <br/><small>Contains HealthChecks for Db2, based on the nuget packages `Net.IBM.Data.Db2` (Windows), `Net.IBM.Data.Db2-lnx` (Linux) and `Net.IBM.Data.Db2-osx` (OSX).</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.DB2?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.DB2/#readme-body-tab) |
| [NetEvolve.HealthChecks.DuckDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.DuckDB/) <br/><small>Contains HealthChecks for DuckDB, based on the nuget package `DuckDB.NET.Data`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.DuckDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.DuckDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.Elasticsearch](https://www.nuget.org/packages/NetEvolve.HealthChecks.Elasticsearch/) <br/><small>Contains HealthChecks for Elasticsearch, based on the nuget package `Elastic.Clients.Elasticsearch`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Elasticsearch?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Elasticsearch/#readme-body-tab) |
| [NetEvolve.HealthChecks.EventStoreDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.EventStoreDb/) ❌ **DEPRECATED**<br/><small>Contains HealthChecks for EventStoreDb, based on the nuget package `EventStore.Client.Grpc.Streams`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.EventStoreDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.EventStoreDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Firebird](https://www.nuget.org/packages/NetEvolve.HealthChecks.Firebird/) <br/><small>Contains HealthChecks for Firebird, based on the nuget package `FirebirdSql.Data.FirebirdClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Firebird?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Firebird/#readme-body-tab) |
| [NetEvolve.HealthChecks.Garnet](https://www.nuget.org/packages/NetEvolve.HealthChecks.Garnet/) <br/><small>Contains HealthChecks for Microsoft Garnet, based on the NuGet package `Microsoft.Garnet`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Garnet?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Garnet/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/) <br/><small>Contains HealthChecks for various GCP services.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.BigQuery](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/) <br/><small>Contains HealthChecks for Google Cloud Platform BigQuery, based on the nuget package `Google.Cloud.BigQuery.V2`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.BigQuery?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.Bigtable](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/) <br/><small>Contains HealthChecks for Google Cloud Platform Bigtable, based on the nuget package `Google.Cloud.Bigtable.Admin.V2`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Bigtable?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.Firestore](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/) <br/><small>Contains HealthChecks for Google Cloud Platform Firestore, based on the nuget package `Google.Cloud.Firestore`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Firestore?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.PubSub](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/) <br/><small>Contains HealthChecks for Google Cloud Platform Pub/Sub, based on the nuget package `Google.Cloud.PubSub.V1`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.PubSub?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.SecretManager](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.SecretManager/) <br/><small>Contains HealthChecks for Google Cloud Secret Manager, based on the nuget package `Google.Cloud.SecretManager.V1`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.SecretManager?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.SecretManager/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.Spanner](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/) <br/><small>Contains HealthChecks for Google Cloud Spanner, based on the nuget package `Google.Cloud.Spanner.Data`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Spanner?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/#readme-body-tab) |
| [NetEvolve.HealthChecks.GCP.Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/) <br/><small>Contains HealthChecks for Google Cloud Storage, based on the nuget package `Google.Cloud.Storage.V1`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Storage?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/#readme-body-tab) |
| [NetEvolve.HealthChecks.Http](https://www.nuget.org/packages/NetEvolve.HealthChecks.Http/) <br/><small>Contains HealthChecks for HTTP endpoints, based on the HttpClient.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Http?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Http/#readme-body-tab) |
| [NetEvolve.HealthChecks.IbmMQ](https://www.nuget.org/packages/NetEvolve.HealthChecks.IbmMQ/) <br/><small>Contains HealthChecks for IBM MQ, based on the nuget package `IBMMQDotnetClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.IbmMQ?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.IbmMQ/#readme-body-tab) |
| [NetEvolve.HealthChecks.InfluxDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.InfluxDB/) <br/><small>Contains HealthChecks for InfluxDB, based on the nuget package `InfluxDB.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.InfluxDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.InfluxDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.JanusGraph](https://www.nuget.org/packages/NetEvolve.HealthChecks.JanusGraph/) <br/><small>Contains HealthChecks for JanusGraph, based on the nuget package `JanusGraph.Net`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.JanusGraph?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.JanusGraph/#readme-body-tab) |
| [NetEvolve.HealthChecks.Keycloak](https://www.nuget.org/packages/NetEvolve.HealthChecks.Keycloak/) <br/><small>Contains HealthChecks for the Keycloak service, based on the nuget package `Keycloak.Net.Core`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Keycloak?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Keycloak/#readme-body-tab) |
| [NetEvolve.HealthChecks.Kubernetes](https://www.nuget.org/packages/NetEvolve.HealthChecks.Kubernetes/) <br/><small>Contains HealthChecks for Kubernetes, based on the nuget package `KubernetesClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Kubernetes?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Kubernetes/#readme-body-tab) |
| [NetEvolve.HealthChecks.KurrentDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.KurrentDb/) <br/><small>Contains HealthChecks for KurrentDb, based on the nuget package `KurrentDB.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.KurrentDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.KurrentDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.LiteDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.LiteDB/) <br/><small>Contains HealthChecks for litedb, based on the nuget package `LiteDB`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.LiteDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.LiteDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.MariaDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.MariaDb/) <br/><small>Contains HealthChecks for MariaDb, based on the nuget package `MySqlConnector`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.MariaDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.MariaDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Meilisearch](https://www.nuget.org/packages/NetEvolve.HealthChecks.Meilisearch/) <br/><small>Contains HealthChecks for Meilisearch, based on the nuget package `MeiliSearch`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Meilisearch?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Meilisearch/#readme-body-tab) |
| [NetEvolve.HealthChecks.Milvus](https://www.nuget.org/packages/NetEvolve.HealthChecks.Milvus/) <br/><small>Contains HealthChecks for Milvus, based on the nuget package `Milvus.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Milvus?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Milvus/#readme-body-tab) |
| [NetEvolve.HealthChecks.Minio](https://www.nuget.org/packages/NetEvolve.HealthChecks.Minio/) <br/><small>Contains HealthChecks for Minio, based on the nuget package `Minio`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Minio?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Minio/#readme-body-tab) |
| [NetEvolve.HealthChecks.MongoDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.MongoDb/) <br/><small>Contains HealthChecks for MongoDb, based on the nuget package `MongoDB.Driver`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.MongoDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.MongoDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Mosquitto](https://www.nuget.org/packages/NetEvolve.HealthChecks.Mosquitto/) <br/><small>Contains HealthChecks for Mosquitto, based on the nuget package `MQTTnet`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Mosquitto?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Mosquitto/#readme-body-tab) |
| [NetEvolve.HealthChecks.MySql](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql/) <br/><small>Contains HealthChecks for MySql, based on the nuget package `MySql.Data`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.MySql?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql/#readme-body-tab) |
| [NetEvolve.HealthChecks.MySql.Connector](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql.Connector/) <br/><small>Contains HealthChecks for MySql, based on the nuget package `MySqlConnector`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.MySql.Connector?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql.Connector/#readme-body-tab) |
| [NetEvolve.HealthChecks.MySql.Devart](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql.Devart/) <br/><small>Contains HealthChecks for MySql, based on the nuget package `Devart.Data.MySql`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.MySql.Devart?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.MySql.Devart/#readme-body-tab) |
| [NetEvolve.HealthChecks.NATS](https://www.nuget.org/packages/NetEvolve.HealthChecks.NATS/) <br/><small>Contains HealthChecks for NATS, based on the nuget package `NATS.Net`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.NATS?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.NATS/#readme-body-tab) |
| [NetEvolve.HealthChecks.Neo4j](https://www.nuget.org/packages/NetEvolve.HealthChecks.Neo4j/) <br/><small>Contains HealthChecks for Neo4j, based on the nuget package `Neo4j.Driver`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Neo4j?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Neo4j/#readme-body-tab) |
| [NetEvolve.HealthChecks.Npgsql](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql/) <br/><small>Contains HealthChecks for PostgreSQL, based on the nuget package `Npgsql`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Npgsql?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql/#readme-body-tab) |
| [NetEvolve.HealthChecks.Npgsql.Devart](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql.Devart/) <br/><small>Contains HealthChecks for PostgreSQL, based on the nuget package `Devart.Data.PostgreSql`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Npgsql.Devart?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql.Devart/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI/) <br/><small>Contains HealthChecks for various Oracle Cloud Infrastructure (OCI) services.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.Functions](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Functions, based on the nuget package `OCI.DotNetSDK.Functions`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Functions?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.KeyManagement](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Key Management, based on the nuget package `OCI.DotNetSDK.Keymanagement`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.KeyManagement?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.NoSQL](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.NoSQL/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure NoSQL Database, based on the nuget package `OCI.DotNetSDK.Nosql`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.NoSQL?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.NoSQL/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.Notifications](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Notifications/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Notifications, based on the nuget package `OCI.DotNetSDK.Ons`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Notifications?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Notifications/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.ObjectStorage](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ObjectStorage/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Object Storage, based on the nuget package `OCI.DotNetSDK.Objectstorage`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.ObjectStorage?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ObjectStorage/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.Queue](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Queue/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Queue, based on the nuget package `OCI.DotNetSDK.Queue`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Queue?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Queue/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.Secrets](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Secrets/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Vault Secrets, based on the nuget package `OCI.DotNetSDK.Vault`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Secrets?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Secrets/#readme-body-tab) |
| [NetEvolve.HealthChecks.OCI.Streaming](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Streaming/) <br/><small>Contains HealthChecks for Oracle Cloud Infrastructure Streaming, based on the nuget package `OCI.DotNetSDK.Streaming`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Streaming?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Streaming/#readme-body-tab) |
| [NetEvolve.HealthChecks.Odbc](https://www.nuget.org/packages/NetEvolve.HealthChecks.Odbc/) <br/><small>Contains HealthChecks for ODBC data sources, based on the nuget package `System.Data.Odbc`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Odbc?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Odbc/#readme-body-tab) |
| [NetEvolve.HealthChecks.Ollama](https://www.nuget.org/packages/NetEvolve.HealthChecks.Ollama/) <br/><small>Contains HealthChecks for Ollama, based on the NuGet package `OllamaSharp`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Ollama?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Ollama/#readme-body-tab) |
| [NetEvolve.HealthChecks.OpenSearch](https://www.nuget.org/packages/NetEvolve.HealthChecks.OpenSearch/) <br/><small>Contains HealthChecks for OpenSearch, based on the nuget package `OpenSearch.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OpenSearch?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OpenSearch/#readme-body-tab) |
| [NetEvolve.HealthChecks.Oracle](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle/) <br/><small>Contains HealthChecks for Oracle Databases, based on the nuget package `Oracle.ManagedDataAccess.Core`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Oracle?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle/#readme-body-tab) |
| [NetEvolve.HealthChecks.Oracle.Devart](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle.Devart/) <br/><small>Contains HealthChecks for Oracle Databases, based on the nuget package `Devart.Data.Oracle`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Oracle.Devart?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle.Devart/#readme-body-tab) |
| [NetEvolve.HealthChecks.Qdrant](https://www.nuget.org/packages/NetEvolve.HealthChecks.Qdrant/) <br/><small>Contains HealthChecks for Qdrant Vector database, based on the nuget package `Qdrant.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Qdrant?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Qdrant/#readme-body-tab) |
| [NetEvolve.HealthChecks.QuestDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.QuestDB/) <br/><small>Contains HealthChecks for QuestDB, based on `HttpClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.QuestDB?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.QuestDB/#readme-body-tab) |
| [NetEvolve.HealthChecks.RabbitMQ](https://www.nuget.org/packages/NetEvolve.HealthChecks.RabbitMQ/) <br/><small>Contains HealthChecks for RabbitMQ, based on the nuget package `RabbitMQ.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.RabbitMQ?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.RabbitMQ/#readme-body-tab) |
| [NetEvolve.HealthChecks.RavenDb](https://www.nuget.org/packages/NetEvolve.HealthChecks.RavenDb/) <br/><small>Contains HealthChecks for RavenDb, based on the nuget package `RavenDB.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.RavenDb?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.RavenDb/#readme-body-tab) |
| [NetEvolve.HealthChecks.Redis](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/) <br/><small>Contains HealthChecks for Redis, based on the NuGet package `StackExchange.Redis`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Redis?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/#readme-body-tab) |
| [NetEvolve.HealthChecks.Redpanda](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redpanda/) <br/><small>Contains HealthChecks for Redpanda, based on the NuGet package `Confluent.Kafka`. This is a temporary measure; if a dedicated Redpanda client is provided in the future, we will use it immediately.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Redpanda?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redpanda/#readme-body-tab) |
| [NetEvolve.HealthChecks.SendGrid](https://www.nuget.org/packages/NetEvolve.HealthChecks.SendGrid/) <br/><small>Contains HealthChecks for SendGrid, based on the nuget package `SendGrid`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SendGrid?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SendGrid/#readme-body-tab) |
| [NetEvolve.HealthChecks.Seq](https://www.nuget.org/packages/NetEvolve.HealthChecks.Seq/) <br/><small>Contains HealthChecks for the Seq service, based on the nuget package `Seq.Api`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Seq?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Seq/#readme-body-tab) |
| [NetEvolve.HealthChecks.Sftp](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/) <br/><small>Contains HealthChecks for SFTP, based on the nuget package `SSH.NET`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Sftp?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/#readme-body-tab) |
| [NetEvolve.HealthChecks.Smtp](https://www.nuget.org/packages/NetEvolve.HealthChecks.Smtp/) <br/><small>Contains HealthChecks for SMTP, based on the nuget package `MailKit`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Smtp?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Smtp/#readme-body-tab) |
| [NetEvolve.HealthChecks.SqlEdge](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlEdge/) ❌ **DEPRECATED**<br/><small>Contains HealthChecks for SqlEdge, based on the nuget package `Microsoft.Data.SqlClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SqlEdge?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlEdge/#readme-body-tab) |
| [NetEvolve.HealthChecks.SQLite](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite/) <br/><small>Contains HealthChecks for SQLite, based on the nuget package `Microsoft.Data.Sqlite`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SQLite?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite/#readme-body-tab) |
| [NetEvolve.HealthChecks.SQLite.Devart](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Devart/) <br/><small>Contains HealthChecks for SQLite, based on the nuget package `Devart.Data.SQLite`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SQLite.Devart?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Devart/#readme-body-tab) |
| [NetEvolve.HealthChecks.SQLite.Legacy](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Legacy/) <br/><small>Contains HealthChecks for SQLite, based on the nuget package `System.Data.Sqlite`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SQLite.Legacy?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Legacy/#readme-body-tab) |
| [NetEvolve.HealthChecks.SqlServer](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer/) <br/><small>Contains HealthChecks for Microsoft SqlServer, based on the nuget package `Microsoft.Data.SqlClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SqlServer?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer/#readme-body-tab) |
| [NetEvolve.HealthChecks.SqlServer.Devart](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer.Devart/) <br/><small>Contains HealthChecks for Microsoft SqlServer, based on the nuget package `Devart.Data.SqlServer`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SqlServer.Devart?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer.Devart/#readme-body-tab) |
| [NetEvolve.HealthChecks.SqlServer.Legacy](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer.Legacy/) <br/><small>Contains HealthChecks for Microsoft SqlServer, based on the nuget package `System.Data.SqlClient`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SqlServer.Legacy?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SqlServer.Legacy/#readme-body-tab) |
| [NetEvolve.HealthChecks.SystemResources](https://www.nuget.org/packages/NetEvolve.HealthChecks.SystemResources/) <br/><small>Contains HealthChecks for the resources of the local system, such as free disk space and memory usage.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SystemResources?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SystemResources/#readme-body-tab) |
| [NetEvolve.HealthChecks.Temporal](https://www.nuget.org/packages/NetEvolve.HealthChecks.Temporal/) <br/><small>Contains HealthChecks for Temporal, based on the nuget package `Temporalio`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Temporal?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Temporal/#readme-body-tab) |
| [NetEvolve.HealthChecks.Typesense](https://www.nuget.org/packages/NetEvolve.HealthChecks.Typesense/) <br/><small>Contains HealthChecks for Typesense, based on the nuget package `Typesense`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Typesense?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Typesense/#readme-body-tab) |
| [NetEvolve.HealthChecks.Vault](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/) <br/><small>Contains HealthChecks for HashiCorp Vault, based on the nuget package `VaultSharp`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Vault?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/#readme-body-tab) |
| [NetEvolve.HealthChecks.Weaviate](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/) <br/><small>Contains HealthChecks for Weaviate, based on the nuget package `Weaviate.Client`.</small> | [![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Weaviate?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/#readme-body-tab) |
<!-- packages:end -->

## Package naming explanation

The package names are based on the following naming schema - `NetEvolve.HealthChecks.<ServiceGroup?>.<ServiceName>.<ServiceVersion?>`

### Explanation of the naming schema

- `NetEvolve` is the name of the organization that maintains this repository.
- `HealthChecks` indicates that this package contains health checks for various services.
- `<ServiceGroup?>` is an optional part that groups related services together. It helps to categorize the health checks based on the service provider or technology.
- `<ServiceName>` is the name of the service for which the health check is provided. It specifies the actual service that the health check is targeting.
- `<ServiceVersion?>` is an optional suffix that identifies a specific implementation or version of the client library used to connect to the service. This is useful when there are multiple client libraries available for the same service, each with different implementations or approaches.

#### ServiceGroup and ServiceName

The `ServiceGroup` is optional and is used to group related services. For example, all azure platform services are grouped under `Azure`. The `ServiceName` is the name of the service for which the health check is provided. For example, `SqlServer` or `MySql`.

The following table lists all planned and used groups. We will add more groups maybe in the future, if the demand is there.

- Apache
- AWS
- Azure
- GCP
- OCI

#### ServiceVersion

The `ServiceVersion` in the package naming schema `NetEvolve.HealthChecks.<ServiceGroup?>.<ServiceName>.<ServiceVersion?>` refers to an optional suffix that identifies a specific implementation or version of the client library used to connect to the service.

This component is used when:

1. Multiple Client Libraries: When there are multiple client libraries available for the same service, each with different implementations or approaches.
2. Legacy vs Modern Implementations: To distinguish between older `Legacy` and newer implementations of a client library for the same service.

This naming convention allows developers to choose the specific client implementation that best matches their existing dependencies without having to change their application architecture. For example, if your application already uses `MySqlConnector`, you would choose the corresponding health check package that uses the same client library.

The `ServiceVersion` is particularly valuable in scenarios where:

- Different client libraries have varying features, performance characteristics, or compatibility.
- You need to maintain compatibility with specific versions of a service.

### Examples in the Repository

1. SQL Server Client Libraries:
   - `NetEvolve.HealthChecks.SqlServer` - Uses the modern `Microsoft.Data.SqlClient`
   - `NetEvolve.HealthChecks.SqlServer.Legacy` - Uses the legacy `System.Data.SqlClient`

2. MySQL Client Libraries:
   - `NetEvolve.HealthChecks.MySql` - Uses the implementation of `MySql.Data`
   - `NetEvolve.HealthChecks.MySql.Connector` - Uses the alternative implementation of `MySqlConnector`

## Supported .NET version

We try to support the LTS and STS versions of .NET ([.NET Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)), as well as the latest preview version of .NET. We will try to support each framework version for at least 3 years, but we can't guarantee it. This depends on the support of related NuGet packages and the .NET platform itself.

| .NET Version                     | Supported              |
| -------------------------------- | :--------------------- |
| **.NET Standard**                | :x: No                 |
| **.NET 9.0 or earlier versions** | :x: No                 |
| **.NET 10.0**                    | :white_check_mark: Yes |
| **.NET 11.0**                    | :white_check_mark: Yes |

Why did we choose this approach? Because we want to be able to take advantage of the latest language features of the .NET platform and the performance gains that come with them. We know that not all of our NuGet packages will gain performance from this, but this is our general strategy and nobody knows what the future will bring.

### Where can I find more information about the end-of-life (EOL) date for the relevant components?

To get more information about the end-of-life (EOL) date for the relevant components, please visit the website of the creators of the components or try the website [endoflife.date](https://endoflife.date/).

## Why not .NET Standard?

With the .NET Standard Microsoft created a specification for APIs that are intended to be available on all .NET implementations. This was a great idea, but it also has some drawbacks. The main drawback is that the .NET Standard is a specification and not an implementation. This means that the real work is done by .NET implementations, such as .NET 5.0 and later versions. Which is why we decided us against the .NET Standard and for the concrete .NET implementations.

See [The future of .NET Standard](https://devblogs.microsoft.com/dotnet/the-future-of-net-standard/) for more details.

## Contributing

We welcome contributions from the community! Please read our [Contributing Guidelines](CONTRIBUTING.md) before submitting a pull request.

## Code of Conduct

This project adheres to the Contributor Covenant [Code of Conduct](CODE_OF_CONDUCT.md). By participating, you are expected to uphold this code. Please report unacceptable behavior to [info@daily-devops.net](mailto:info@daily-devops.net).

## Documentation

- **[Contributing Guidelines](CONTRIBUTING.md)** - How to contribute to this project
- **[Code of Conduct](CODE_OF_CONDUCT.md)** - Community standards and expectations
- **[License](LICENSE)** - Project licensing information

## Versioning

This project uses [GitVersion](https://gitversion.net/) for automated semantic versioning based on Git history and [Conventional Commits](https://www.conventionalcommits.org/).

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/healthchecks/issues)
- **Documentation**: Read the full documentation in this repository

## Related projects

- [NetEvolve.HealthPublishers](https://github.com/dailydevops/healthpublishers) - the sister repository, providing `IHealthCheckPublisher` implementations that publish the health reports produced by the checks in this repository.

## Further reading

- [Configuration-First Health Checks for Modern .NET](https://daily-devops.net/posts/netevolve-healthchecks/): why the packages are driven by configuration
- [NetEvolve.HealthChecks 5.0: 27+ Targeted Probes, Zero Boilerplate](https://daily-devops.net/posts/healthchecks-5-0/): what changed in version 5.0

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
