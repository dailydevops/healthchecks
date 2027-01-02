namespace NetEvolve.HealthChecks.Tests.Unit.Pinecone;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Pinecone;

[TestGroup(nameof(Pinecone))]
public sealed class PineconeOptionsTests
{
    [Test]
    public async Task Options_NotSame_Expected()
    {
        var options1 = new PineconeOptions { Endpoint = new Uri("http://localhost:8080"), Timeout = 5000 };
        var options2 = options1 with { };

        _ = await Assert.That(options1).IsEqualTo(options2).And.IsNotSameReferenceAs(options2);
    }

    [Test]
    public async Task ToString_Always_DoesNotContainTheApiKey()
    {
        var options = new PineconeOptions { ApiKey = "do-not-print" };

        _ = await Assert.That(options.ToString()).DoesNotContain("do-not-print");
    }
}
