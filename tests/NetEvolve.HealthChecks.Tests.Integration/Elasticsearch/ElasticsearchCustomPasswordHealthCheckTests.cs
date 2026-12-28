namespace NetEvolve.HealthChecks.Tests.Integration.Elasticsearch;

using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Tests.Integration.Elasticsearch.Container;

[ClassDataSource<ContainerCustomPassword>(Shared = SharedType.PerClass)]
[InheritsTests]
[TestGroup(nameof(Elasticsearch))]
[TestGroup("Z04TestGroup")]
public sealed class ElasticsearchCustomPasswordHealthCheckTests : ElasticsearchHealthCheckBaseTests
{
    public ElasticsearchCustomPasswordHealthCheckTests(ContainerCustomPassword cluster)
        : base(cluster) { }
}
