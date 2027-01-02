namespace NetEvolve.HealthChecks.Tests.Unit.Grpc;

using System;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Grpc;

[TestGroup(nameof(Grpc))]
public sealed class GrpcOptionsTests
{
    [Test]
    public async Task Options_NotSame_Expected()
    {
        var options1 = new GrpcOptions { Address = new Uri("http://localhost:50051"), Timeout = 5000 };
        var options2 = options1 with { };

        _ = await Assert.That(options1).IsEqualTo(options2).And.IsNotSameReferenceAs(options2);
    }

    [Test]
    public async Task Options_Defaults_Expected()
    {
        var options = new GrpcOptions();

        using (Assert.Multiple())
        {
            _ = await Assert.That(options.ClientMode).IsEqualTo(ClientMode.ServiceProvider);
            _ = await Assert.That(options.KeyedService).IsNull();
            _ = await Assert.That(options.Address).IsNull();
            _ = await Assert.That(options.ServiceName).IsEqualTo(string.Empty);
            _ = await Assert.That(options.Timeout).IsEqualTo(5000);
        }
    }
}
