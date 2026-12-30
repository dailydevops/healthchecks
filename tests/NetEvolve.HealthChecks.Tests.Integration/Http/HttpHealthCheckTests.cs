namespace NetEvolve.HealthChecks.Tests.Integration.Http;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Http;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

[TestGroup(nameof(Http))]
[TestGroup("Z03TestGroup")]
public class HttpHealthCheckTests : HealthCheckTestBase
{
    [Test]
    public async Task AddHttp_UseOptions_WithInvalidUri_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestInvalidUri", options =>
                {
                    options.Uri = "https://invalid-domain-that-does-not-exist-12345.com";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            clearJToken: RemoveMessages,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddHttp_WithLocalServer_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that responds with HTTP 200 OK
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.OK;
                            await context.Response.WriteAsync("OK", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks => _ = healthChecks.AddHttp("TestValidEndpoint", options => options.Uri = testServerUrl),
            HealthStatus.Healthy,
            serviceBuilder: services =>
            {
                // Register the test server's HttpClient to be used by the health check
                _ = services.AddSingleton(testServer.CreateClient());
            },
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithKeyedLocalServer_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that responds with HTTP 200 OK
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.OK;
                            await context.Response.WriteAsync("OK", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestValidKeyedEndpoint", options =>
                {
                    options.Uri = testServerUrl;
                    options.KeyedService = "http-test";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services =>
            {
                // Register the test server's HttpClient to be used by the health check as a keyed service
                _ = services.AddKeyedSingleton("http-test", testServer.CreateClient());
            },
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithNon200StatusCode_ConfiguredToAccept_ReturnsHealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that returns HTTP 201 Created
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.Created;
                            await context.Response.WriteAsync("Created", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestCustomStatus", options =>
                {
                    options.Uri = testServerUrl;
                    options.ExpectedHttpStatusCodes.Add(201);
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => _ = services.AddSingleton(testServer.CreateClient()),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithNon200StatusCode_NotConfiguredToAccept_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that returns HTTP 201 Created
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.Created;
                            await context.Response.WriteAsync("Created", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestUnexpectedStatus", options =>
                {
                    options.Uri = testServerUrl;
                    // Default ExpectedHttpStatusCodes is [200], so 201 should be unhealthy
                });
            },
            HealthStatus.Unhealthy,
            serviceBuilder: services => _ = services.AddSingleton(testServer.CreateClient()),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithPostMethod_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that validates POST method
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            if (context.Request.Method == "POST")
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.OK;
                                await context.Response.WriteAsync("OK", cancellationToken);
                            }
                            else
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.MethodNotAllowed;
                                await context.Response.WriteAsync("Method not allowed", cancellationToken);
                            }
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestPostMethod", options =>
                {
                    options.Uri = testServerUrl;
                    options.HttpMethod = "POST";
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => _ = services.AddSingleton(testServer.CreateClient()),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithCustomHeaders_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that validates headers
        const string expectedHeader = "X-Test-Header";
        const string expectedValue = "TestValue";

        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            if (
                                context.Request.Headers.TryGetValue(expectedHeader, out var values)
                                && values.Count == 1
                                && values[0] == expectedValue
                            )
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.OK;
                                await context.Response.WriteAsync("OK", cancellationToken);
                            }
                            else
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                                await context.Response.WriteAsync("Missing or invalid header", cancellationToken);
                            }
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestHeaders", options =>
                {
                    options.Uri = testServerUrl;
                    options.Headers.Add(expectedHeader, expectedValue);
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => _ = services.AddSingleton(testServer.CreateClient()),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithRequestBody_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that validates request body
        const string expectedContentType = "application/json";
        const string expectedContent = "{\"test\":\"value\"}";

        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            // Only check requests with content
                            if (context.Request.ContentLength > 0)
                            {
                                // Validate content type
                                var contentType = context.Request.ContentType;
                                if (
                                    !string.IsNullOrWhiteSpace(contentType)
                                    && contentType.StartsWith(expectedContentType, StringComparison.OrdinalIgnoreCase)
                                )
                                {
                                    // Read the body content
                                    using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
                                    var body = await reader.ReadToEndAsync(cancellationToken);
                                    if (body == expectedContent)
                                    {
                                        context.Response.StatusCode = (int)HttpStatusCode.OK;
                                        await context.Response.WriteAsync("OK", cancellationToken);
                                        return;
                                    }
                                }
                                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                                await context.Response.WriteAsync("Invalid content or content type", cancellationToken);
                                return;
                            }
                            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                            await context.Response.WriteAsync("No content", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        // Create a client for the TestServer
        var client = testServer.CreateClient();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestRequestBody", options =>
                {
                    options.Uri = testServerUrl;
                    options.HttpMethod = "POST";
                    options.ContentType = expectedContentType;
                    options.Content = expectedContent;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => _ = services.AddSingleton(client),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithSlowEndpoint_TimeoutExceeded_ReturnsDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that has a delayed response
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            // Delay for 1 second
                            await Task.Delay(1000, cancellationToken);
                            context.Response.StatusCode = (int)HttpStatusCode.OK;
                            await context.Response.WriteAsync("OK but slow", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server with a 500ms timeout
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddHttp("TestTimeout", options =>
                {
                    options.Uri = testServerUrl;
                    options.Timeout = 1;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => _ = services.AddSingleton(testServer.CreateClient()),
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_WithRedirect_AllowRedirect_ReturnsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var server = await StartRedirectingServerAsync(cancellationToken);

        await RunAndVerify(healthChecks => healthChecks.AddHttp("TestRedirect", options =>
                {
                    options.Uri = server.Urls.First();
                    options.AllowAutoRedirect = true;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);
    }

    [Test]
    public async Task AddHttp_WithRedirect_DisallowRedirect_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var server = await StartRedirectingServerAsync(cancellationToken);

        await RunAndVerify(healthChecks => healthChecks.AddHttp("TestNoRedirect", options =>
                {
                    options.Uri = server.Urls.First();
                    options.AllowAutoRedirect = false;
                }), HealthStatus.Unhealthy, cancellationToken: cancellationToken);
    }

    [Test]
    public async Task AddHttp_WithRedirect_DisallowRedirectAndKeyedService_UsesKeyedClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var server = await StartRedirectingServerAsync(cancellationToken);
        using var client = new HttpClient();

        // The option is ignored, the keyed client follows redirects.
        await RunAndVerify(healthChecks => healthChecks.AddHttp("TestKeyedRedirect", options =>
                {
                    options.Uri = server.Urls.First();
                    options.KeyedService = "redirect";
                    options.AllowAutoRedirect = false;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton("redirect", client), cancellationToken: cancellationToken);
    }

    // A real server, because the client of a TestServer never follows redirects.
    private static async Task<WebApplication> StartRedirectingServerAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var app = WebApplication.CreateSlimBuilder().Build();
        app.Urls.Add("http://127.0.0.1:0");
        _ = app.MapGet("/", () => Results.Redirect("/login"));
        _ = app.MapGet("/login", () => Results.Ok());
        await app.StartAsync(cancellationToken);

        return app;
    }

    [Test]
    public async Task AddHttp_UseConfiguration_WithInvalidUri_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddHttp("TestInvalidUri"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Http:TestInvalidUri:Uri", "https://invalid-domain-that-does-not-exist-12345.com" },
                    { "HealthChecks:Http:TestInvalidUri:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            clearJToken: RemoveMessages,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddHttp_UseConfiguration_WithLocalServer_ReturnsHealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that responds with HTTP 200 OK
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.OK;
                            await context.Response.WriteAsync("OK", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks => healthChecks.AddHttp("TestConfigurationHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Http:TestConfigurationHealthy:Uri", testServerUrl },
                    { "HealthChecks:Http:TestConfigurationHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services =>
            {
                // Register the test server's HttpClient to be used by the health check
                _ = services.AddSingleton(testServer.CreateClient());
            },
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    [Test]
    public async Task AddHttp_UseConfiguration_WithKeyedLocalServer_ReturnsHealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Set up a test server that responds with HTTP 200 OK
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                _ = webBuilder
                    .UseTestServer()
                    .Configure(app =>
                    {
                        app.Run(async context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.OK;
                            await context.Response.WriteAsync("OK", cancellationToken);
                        });
                    });
            })
            .Build();
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        using var testServer = host.GetTestServer();
        var testServerUrl = testServer.BaseAddress.ToString().TrimEnd('/');

        // Run the health check against the test server
        await RunAndVerify(
            healthChecks => healthChecks.AddHttp("TestConfigurationKeyedHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Http:TestConfigurationKeyedHealthy:KeyedService", "http-test" },
                    { "HealthChecks:Http:TestConfigurationKeyedHealthy:Uri", testServerUrl },
                    { "HealthChecks:Http:TestConfigurationKeyedHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services =>
            {
                // Register the test server's HttpClient to be used by the health check as a keyed service
                _ = services.AddKeyedSingleton("http-test", testServer.CreateClient());
            },
            cancellationToken: cancellationToken
        );

        await host.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    // The messages of socket errors depend on the operating system.
    private static Argon.JToken? RemoveMessages(Argon.JToken? token)
    {
        var exception = token?["results"]?[0]?["exception"];
        exception?["message"]?.Parent?.Remove();
        exception?["innerExceptions"]?[0]?["message"]?.Parent?.Remove();
        return token;
    }
}
