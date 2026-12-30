namespace NetEvolve.HealthChecks.Azure.IotHub;

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;

/// <summary>
/// Holds the token for the <c>ServiceClient</c>, which can only request it synchronously and without cancellation.
/// </summary>
internal sealed class CachedTokenCredential(TokenCredential credential) : TokenCredential
{
    private static readonly TokenRequestContext _requestContext = new TokenRequestContext([
        "https://iothubs.azure.net/.default",
    ]);

    // The ServiceClient requests a new token when less than 10 minutes remain, it must already be here by then.
    private static readonly TimeSpan _refreshThreshold = TimeSpan.FromMinutes(11);

    // AccessToken is a struct, the box allows overlapping probes to replace it atomically.
    private StrongBox<AccessToken>? _token;

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expiresOn = _token?.Value.ExpiresOn ?? DateTimeOffset.MinValue;
        if (expiresOn - TimeProvider.System.GetUtcNow() < _refreshThreshold)
        {
            var token = await credential.GetTokenAsync(_requestContext, cancellationToken).ConfigureAwait(false);
            _token = new StrongBox<AccessToken>(token);
        }
    }

    public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
        _token!.Value;

    public override ValueTask<AccessToken> GetTokenAsync(
        TokenRequestContext requestContext,
        CancellationToken cancellationToken
    ) => ValueTask.FromResult(_token!.Value);
}
