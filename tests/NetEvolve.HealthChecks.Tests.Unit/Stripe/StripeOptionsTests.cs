namespace NetEvolve.HealthChecks.Tests.Unit.Stripe;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Stripe;

[TestGroup(nameof(Stripe))]
public sealed class StripeOptionsTests
{
    [Test]
    public async Task Options_NotSame_Expected()
    {
        var options1 = new StripeOptions { Endpoint = new Uri("http://localhost:12111"), Timeout = 5000 };
        var options2 = options1 with { };

        _ = await Assert.That(options1).IsEqualTo(options2).And.IsNotSameReferenceAs(options2);
    }

    [Test]
    public async Task ToString_Always_DoesNotContainTheApiKey()
    {
        var options = new StripeOptions { ApiKey = "do-not-print" };

        _ = await Assert.That(options.ToString()).DoesNotContain("do-not-print");
    }
}
