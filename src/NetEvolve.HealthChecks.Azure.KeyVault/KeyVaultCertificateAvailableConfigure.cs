namespace NetEvolve.HealthChecks.Azure.KeyVault;

using System;
using System.Threading;
using global::Azure.Security.KeyVault.Certificates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class KeyVaultCertificateAvailableConfigure
    : IConfigureNamedOptions<KeyVaultCertificateAvailableOptions>,
        IValidateOptions<KeyVaultCertificateAvailableOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public KeyVaultCertificateAvailableConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, KeyVaultCertificateAvailableOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AzureKeyVaultCertificate:{name}", options);
    }

    public void Configure(KeyVaultCertificateAvailableOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, KeyVaultCertificateAvailableOptions options)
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

    private static ValidateOptionsResult ValidateModeDefaultAzureCredentials(
        KeyVaultCertificateAvailableOptions options
    )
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

    private static ValidateOptionsResult ValidateModeClientSecretCredential(KeyVaultCertificateAvailableOptions options)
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

    private ValidateOptionsResult ValidateModeServiceProvider(KeyVaultCertificateAvailableOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<CertificateClient>()
            : _serviceProvider.GetKeyedService<CertificateClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(CertificateClient)}` registered. Please execute `builder.AddAzureClients()`."
            );
        }

        return Success;
    }
}
