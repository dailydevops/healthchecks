namespace NetEvolve.HealthChecks.Azure.KeyVault;

using System;
using System.Threading;
using global::Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class KeyVaultSecretAvailableConfigure
    : IConfigureNamedOptions<KeyVaultSecretAvailableOptions>,
        IValidateOptions<KeyVaultSecretAvailableOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public KeyVaultSecretAvailableConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, KeyVaultSecretAvailableOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AzureKeyVaultSecret:{name}", options);
    }

    public void Configure(KeyVaultSecretAvailableOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, KeyVaultSecretAvailableOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        var mode = options.Mode;

        return options.Mode switch
        {
            KeyVaultClientCreationMode.ServiceProvider => ValidateModeServiceProvider(options),
            KeyVaultClientCreationMode.DefaultAzureCredentials => ValidateModeDefaultAzureCredentials(options),
            KeyVaultClientCreationMode.ClientSecretCredential => ValidateModeClientSecretCredential(options),
            null => Fail("The client creation mode cannot be null."),
            _ => Fail($"The mode `{mode}` is not supported."),
        };
    }

    private static ValidateOptionsResult ValidateModeDefaultAzureCredentials(KeyVaultSecretAvailableOptions options)
    {
        if (options.VaultUri is null)
        {
            return Fail(
                $"The vault url cannot be null when using `{nameof(KeyVaultClientCreationMode.DefaultAzureCredentials)}` mode."
            );
        }

        if (!options.VaultUri.IsAbsoluteUri)
        {
            return Fail(
                $"The vault url must be an absolute url when using `{nameof(KeyVaultClientCreationMode.DefaultAzureCredentials)}` mode."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateModeClientSecretCredential(KeyVaultSecretAvailableOptions options)
    {
        if (options.VaultUri is null)
        {
            return Fail(
                $"The vault url cannot be null when using `{nameof(KeyVaultClientCreationMode.ClientSecretCredential)}` mode."
            );
        }

        if (!options.VaultUri.IsAbsoluteUri)
        {
            return Fail(
                $"The vault url must be an absolute url when using `{nameof(KeyVaultClientCreationMode.ClientSecretCredential)}` mode."
            );
        }

        if (string.IsNullOrWhiteSpace(options.TenantId))
        {
            return Fail(
                $"The tenant id cannot be null or whitespace when using `{nameof(KeyVaultClientCreationMode.ClientSecretCredential)}` mode."
            );
        }

        if (string.IsNullOrWhiteSpace(options.ClientId))
        {
            return Fail(
                $"The client id cannot be null or whitespace when using `{nameof(KeyVaultClientCreationMode.ClientSecretCredential)}` mode."
            );
        }

        if (string.IsNullOrWhiteSpace(options.ClientSecret))
        {
            return Fail(
                $"The client secret cannot be null or whitespace when using `{nameof(KeyVaultClientCreationMode.ClientSecretCredential)}` mode."
            );
        }

        return Success;
    }

    private ValidateOptionsResult ValidateModeServiceProvider(KeyVaultSecretAvailableOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<SecretClient>()
            : _serviceProvider.GetKeyedService<SecretClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(SecretClient)}` registered. Please execute `builder.AddAzureClients()`."
            );
        }

        return Success;
    }
}
