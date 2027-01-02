# NetEvolve.HealthChecks.AWS

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This bundle package provides health checks for various AWS services. For specific information about the health checks, please refer to the documentation of the individual packages.

## Features

- Bundles the health check packages for AWS services, one package reference is enough
- Every health check is configurable from code, `appsettings.json`, or any configuration provider
- Several instances of a health check can be registered under different names

## Supported AWS Services

- [Amazon Elastic Container Registry (ECR)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.ECR/)
- [Amazon EventBridge](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EventBridge/)
- [Amazon Kinesis Data Streams](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.Kinesis/)
- [AWS Certificate Manager (ACM)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CertificateManager/)
- [AWS CloudWatch](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/)
- [AWS DynamoDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/)
- [AWS Elastic Compute Cloud (EC2)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/)
- [AWS Key Management Service (KMS)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/)
- [AWS Secrets Manager](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SecretsManager/)
- [AWS Simple Notification Service (SNS)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/)
- [AWS Simple Queue Service (SQS)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SQS/)
- [AWS Simple Storage Service (S3)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.S3/)
- [AWS Systems Manager Parameter Store](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/)

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.AWS
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.AWS
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.AWS" />
```

## Quick Start

This package has no registration method of its own. Register each health check with the extension method of the individual package, its documentation contains the examples.

## Requirements

- .NET 10.0 or higher

## Related Packages

- [**NetEvolve.HealthChecks.AWS.CertificateManager**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CertificateManager/) - Contains HealthChecks for AWS Certificate Manager (ACM).
- [**NetEvolve.HealthChecks.AWS.CloudWatch**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/) - Contains HealthChecks for AWS CloudWatch.
- [**NetEvolve.HealthChecks.AWS.DynamoDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/) - Contains HealthChecks for AWS DynamoDB.
- [**NetEvolve.HealthChecks.AWS.EC2**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/) - Contains HealthChecks for AWS Elastic Compute Cloud (EC2).
- [**NetEvolve.HealthChecks.AWS.ECR**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.ECR/) - Contains HealthChecks for Amazon Elastic Container Registry (ECR).
- [**NetEvolve.HealthChecks.AWS.EventBridge**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EventBridge/) - Contains HealthChecks for Amazon EventBridge.
- [**NetEvolve.HealthChecks.AWS.KMS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/) - Contains HealthChecks for AWS Key Management Service (KMS).
- [**NetEvolve.HealthChecks.AWS.Kinesis**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.Kinesis/) - Contains HealthChecks for Amazon Kinesis Data Streams.
- [**NetEvolve.HealthChecks.AWS.S3**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.S3/) - Contains HealthChecks for AWS Simple Storage Service (S3).
- [**NetEvolve.HealthChecks.AWS.SNS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/) - Contains HealthChecks for AWS Simple Notification Service (SNS).
- [**NetEvolve.HealthChecks.AWS.SQS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SQS/) - Contains HealthChecks for AWS Simple Queue Service (SQS).
- [**NetEvolve.HealthChecks.AWS.SecretsManager**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SecretsManager/) - Contains HealthChecks for AWS Secrets Manager.
- [**NetEvolve.HealthChecks.AWS.SystemsManager**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/) - Contains HealthChecks for AWS Systems Manager Parameter Store.
- [**NetEvolve.HealthChecks**](https://www.nuget.org/packages/NetEvolve.HealthChecks/) - Contains general application HealthChecks.

## Documentation

For complete documentation, please visit the [official documentation](https://github.com/dailydevops/healthchecks/blob/main/README.md).

## Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/healthchecks/blob/main/CONTRIBUTING.md) before submitting a pull request.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/healthchecks/issues)
- **Documentation**: Read the full documentation at [https://github.com/dailydevops/healthchecks](https://github.com/dailydevops/healthchecks)

## Further reading

- [Configuration-First Health Checks for Modern .NET](https://daily-devops.net/posts/netevolve-healthchecks/): why the packages are driven by configuration
- [NetEvolve.HealthChecks 5.0: 27+ Targeted Probes, Zero Boilerplate](https://daily-devops.net/posts/healthchecks-5-0/): what changed in version 5.0

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dailydevops/healthchecks/blob/main/LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
