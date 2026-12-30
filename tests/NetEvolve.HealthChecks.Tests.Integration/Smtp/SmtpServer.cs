namespace NetEvolve.HealthChecks.Tests.Integration.Smtp;

using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Mailpit;
using TUnit.Core.Interfaces;

public sealed class SmtpServer : IAsyncInitializer, IAsyncDisposable
{
    private readonly MailpitContainer _container = new MailpitBuilder(
        /*dockerimage*/"axllent/mailpit:v1.30"
    )
        .WithSmtpAuthCredentials(new NetworkCredential(Username, Password), allowInsecure: true)
        .WithLogger(NullLogger.Instance)
        .Build();

    internal const string Username = "test-user";
    internal const string Password = "test-password";

    public string Host => _container.Hostname;

    public int Port => _container.SmtpPort;

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
