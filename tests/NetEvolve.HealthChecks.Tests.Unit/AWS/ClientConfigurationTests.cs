namespace NetEvolve.HealthChecks.Tests.Unit.AWS;

using System;
using System.Reflection;
using System.Threading.Tasks;
using Amazon;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.CloudWatch;
using NetEvolve.HealthChecks.AWS.DynamoDB;
using NetEvolve.HealthChecks.AWS.EC2;
using NetEvolve.HealthChecks.AWS.Kinesis;
using NetEvolve.HealthChecks.AWS.KMS;
using NetEvolve.HealthChecks.AWS.S3;
using NetEvolve.HealthChecks.AWS.SecretsManager;
using NetEvolve.HealthChecks.AWS.SNS;
using NetEvolve.HealthChecks.AWS.SQS;
using NetEvolve.HealthChecks.AWS.SystemsManager;

[TestGroup(nameof(AWS))]
public sealed class ClientConfigurationTests
{
    private const string TestName = "Test";
    private const string Endpoint = "http://localhost:4566";

    public static Type[] OptionsTypes() =>
        [
            typeof(CloudWatchOptions),
            typeof(DynamoDbOptions),
            typeof(ElasticComputeCloudOptions),
            typeof(KeyManagementServiceOptions),
            typeof(KinesisOptions),
            typeof(SecretsManagerOptions),
            typeof(SimpleNotificationServiceOptions),
            typeof(SimpleQueueServiceOptions),
            typeof(SimpleStorageServiceOptions),
            typeof(SystemsManagerOptions),
        ];

    [Test]
    [MethodDataSource(nameof(OptionsTypes))]
    public async Task GetClient_WhenServiceUrlIsSet_UsesRegionEndpointOnlyForSigning(Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        // Arrange
        var both = CreateOptions(optionsType, Endpoint, RegionEndpoint.EUCentral1);
        var onlyServiceUrl = CreateOptions(optionsType, Endpoint);
        var onlyRegion = CreateOptions(optionsType, region: RegionEndpoint.EUCentral1);

        // Act
        var bothConfig = GetClientConfig(both);
        var onlyServiceUrlConfig = GetClientConfig(onlyServiceUrl);
        var onlyRegionConfig = GetClientConfig(onlyRegion);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(bothConfig.ServiceURL?.TrimEnd('/')).IsEqualTo(Endpoint);
            _ = await Assert.That(bothConfig.AuthenticationRegion).IsEqualTo("eu-central-1");
            _ = await Assert.That(onlyServiceUrlConfig.ServiceURL?.TrimEnd('/')).IsEqualTo(Endpoint);
            _ = await Assert.That(onlyServiceUrlConfig.AuthenticationRegion).IsNull();
            _ = await Assert.That(onlyRegionConfig.ServiceURL).IsNull();
            _ = await Assert.That(onlyRegionConfig.RegionEndpoint).IsEqualTo(RegionEndpoint.EUCentral1);
        }
    }

    [Test]
    [NotInParallel]
    [MethodDataSource(nameof(OptionsTypes))]
    public async Task GetClient_WhenModeIsMissing_UsesServiceUrlWithDefaultCredentials(Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        // Arrange
        const string accessKeyVariable = "AWS_ACCESS_KEY_ID";
        const string secretKeyVariable = "AWS_SECRET_ACCESS_KEY";
        var options = CreateOptions(optionsType, Endpoint);
        var previousAccessKey = Environment.GetEnvironmentVariable(accessKeyVariable);
        var previousSecretKey = Environment.GetEnvironmentVariable(secretKeyVariable);

        try
        {
            // The EC2 client resolves the default credentials as soon as it is created.
            Environment.SetEnvironmentVariable(accessKeyVariable, "test");
            Environment.SetEnvironmentVariable(secretKeyVariable, "test");

            // Act
            var config = GetClientConfig(options, useKeys: false);

            // Assert
            _ = await Assert.That(config.ServiceURL?.TrimEnd('/')).IsEqualTo(Endpoint);
        }
        finally
        {
            Environment.SetEnvironmentVariable(accessKeyVariable, previousAccessKey);
            Environment.SetEnvironmentVariable(secretKeyVariable, previousSecretKey);
        }
    }

    [Test]
    [MethodDataSource(nameof(OptionsTypes))]
    public async Task Validate_WhenServiceUrlIsMissing_RequiresRegionEndpoint(Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        // Arrange
        var onlyRegion = CreateOptions(optionsType, region: RegionEndpoint.EUCentral1);
        var neither = CreateOptions(optionsType);

        // Act
        var onlyRegionResult = Validate(onlyRegion);
        var neitherResult = Validate(neither);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(onlyRegionResult.FailureMessage).IsNull();
            // EC2 falls back to the default region of the SDK.
            _ = await Assert.That(neitherResult.Failed).IsEqualTo(optionsType != typeof(ElasticComputeCloudOptions));
        }
    }

    [Test]
    [MethodDataSource(nameof(OptionsTypes))]
    public async Task Configure_WhenRegionEndpointIsConfigured_BindsSystemName(Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        // Act
        var region = ConfigureRegionEndpoint(optionsType, "eu-central-1");
        var emptyRegion = ConfigureRegionEndpoint(optionsType, "");
        var missingRegion = ConfigureRegionEndpoint(optionsType, null);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(region).IsEqualTo(RegionEndpoint.EUCentral1);
            _ = await Assert.That(emptyRegion).IsNull();
            _ = await Assert.That(missingRegion).IsNull();
        }
    }

    [Test]
    [MethodDataSource(nameof(OptionsTypes))]
    public async Task Validate_WhenKeysAreSetWithoutMode_ReturnsFailWithMode(Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        // Arrange
        var noKeys = CreateOptions(optionsType, Endpoint);
        var accessKey = CreateOptions(optionsType, Endpoint);
        Set(accessKey, "AccessKey", "test");
        var secretKey = CreateOptions(optionsType, Endpoint);
        Set(secretKey, "SecretKey", "test");
        var bothKeys = CreateOptions(optionsType, Endpoint);
        Set(bothKeys, "AccessKey", "test");
        Set(bothKeys, "SecretKey", "test");

        // Act
        var noKeysResult = Validate(noKeys);
        var accessKeyResult = Validate(accessKey);
        var secretKeyResult = Validate(secretKey);
        var bothKeysResult = Validate(bothKeys);

        // Assert
        const string expected =
            "The access key and the secret key require the mode. Set `Mode` to `BasicAuthentication` or remove the keys.";
        using (Assert.Multiple())
        {
            _ = await Assert.That(noKeysResult.FailureMessage).IsNull();
            _ = await Assert.That(accessKeyResult.FailureMessage).IsEqualTo(expected);
            _ = await Assert.That(secretKeyResult.FailureMessage).IsEqualTo(expected);
            _ = await Assert.That(bothKeysResult.FailureMessage).IsEqualTo(expected);
        }
    }

    private static object CreateOptions(Type optionsType, string? endpoint = null, RegionEndpoint? region = null)
    {
        var options = Activator.CreateInstance(optionsType)!;
        foreach (var property in optionsType.GetProperties())
        {
            // Every other text is the name of a resource.
            if (property.PropertyType == typeof(string) && property.Name is not ("AccessKey" or "SecretKey"))
            {
                property.SetValue(options, property.Name == "ServiceUrl" ? endpoint : "test");
            }
        }

        Set(options, "RegionEndpoint", region);

        return options;
    }

    private static void Set(object options, string property, object? value) =>
        options.GetType().GetProperty(property)!.SetValue(options, value);

    private static IClientConfig GetClientConfig(object options, bool useKeys = true)
    {
        if (useKeys)
        {
            Set(options, "AccessKey", "test");
            Set(options, "SecretKey", "test");
        }

        var mode = options.GetType().GetProperty("Mode")!;
        var basicAuthentication = Enum.ToObject(Nullable.GetUnderlyingType(mode.PropertyType)!, 0);
        mode.SetValue(options, useKeys ? basicAuthentication : null);

        var healthCheckType = Array.Find(options.GetType().Assembly.GetTypes(), x =>
            x.Name.EndsWith("HealthCheck", StringComparison.Ordinal)
        )!;
        using var serviceProvider = new ServiceCollection()
            .AddOptions()
            .AddSingleton(healthCheckType)
            .BuildServiceProvider();
        var client = (IAmazonService)
            healthCheckType
                .GetMethod("GetClient", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(serviceProvider.GetRequiredService(healthCheckType), [TestName, options])!;

        return client.Config;
    }

    private static ValidateOptionsResult Validate(object options)
    {
        var configure = CreateConfigure(options.GetType(), new ConfigurationBuilder().Build());

        return (ValidateOptionsResult)
            configure
                .GetType()
                .GetMethod("Validate", [typeof(string), options.GetType()])!
                .Invoke(configure, [TestName, options])!;
    }

    private static object? ConfigureRegionEndpoint(Type optionsType, string? region)
    {
        // The section is named after the package, for example AWSCloudWatch.
        var section = $"AWS{optionsType.Namespace![(optionsType.Namespace!.LastIndexOf('.') + 1)..]}";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new($"HealthChecks:{section}:{TestName}:RegionEndpoint", region)])
            .Build();
        var configure = CreateConfigure(optionsType, configuration);
        var options = Activator.CreateInstance(optionsType)!;
        _ = configure
            .GetType()
            .GetMethod("Configure", [typeof(string), optionsType])!
            .Invoke(configure, [TestName, options]);

        return optionsType.GetProperty("RegionEndpoint")!.GetValue(options);
    }

    private static object CreateConfigure(Type optionsType, IConfiguration configuration) =>
        Activator.CreateInstance(
            Array.Find(
                optionsType.Assembly.GetTypes(),
                typeof(IValidateOptions<>).MakeGenericType(optionsType).IsAssignableFrom
            )!,
            configuration
        )!;
}
