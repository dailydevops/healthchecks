namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Net;
using System.Net.Sockets;

/// <summary>
/// Occupies a free loopback port without listening on it, so that every connection is refused.
/// </summary>
internal sealed class RefusedEndpoint : IDisposable
{
    private readonly Socket _socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

    public RefusedEndpoint() => _socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));

    public int Port => ((IPEndPoint)_socket.LocalEndPoint!).Port;

    public string Address => $"http://127.0.0.1:{Port}";

    public void Dispose() => _socket.Dispose();
}
