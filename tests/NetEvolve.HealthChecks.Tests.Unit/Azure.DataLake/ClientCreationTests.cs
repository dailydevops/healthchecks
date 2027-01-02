namespace NetEvolve.HealthChecks.Tests.Unit.Azure.DataLake;

using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DataLake;

[TestGroup($"{nameof(Azure)}.{nameof(DataLake)}")]
public class ClientCreationTests
{
    [Test]
    public void CreateDataLakeServiceClient_InvalidMode_ThrowUnreachableException()
    {
        var options = new DataLakeFileSystemAvailableOptions { Mode = (DataLakeClientCreationMode)13 };
        var serviceProvider = new ServiceCollection().BuildServiceProvider();

        _ = Assert.Throws<UnreachableException>(() =>
            ClientCreation.CreateDataLakeServiceClient(options, serviceProvider)
        );
    }

    [Test]
    public void CreateDataLakeServiceClient_ModeServiceProvider_ThrowUnreachableException()
    {
        var options = new DataLakeFileSystemAvailableOptions { Mode = DataLakeClientCreationMode.ServiceProvider };
        var serviceProvider = new ServiceCollection().BuildServiceProvider();

        _ = Assert.Throws<UnreachableException>(() =>
            ClientCreation.CreateDataLakeServiceClient(options, serviceProvider)
        );
    }
}
