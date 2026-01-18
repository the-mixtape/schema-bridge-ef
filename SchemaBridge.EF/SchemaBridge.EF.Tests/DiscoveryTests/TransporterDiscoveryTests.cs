using SchemaBridge.EF.Helpers;
using SchemaBridge.EF.Tests.DiscoveryTests.Transporters;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldContext;

namespace SchemaBridge.EF.Tests.DiscoveryTests;

public class TransporterDiscoveryTests
{
    [Fact]
    public void FindTableTransporters_DoesNotReturnTransporters_ForOtherContexts()
    {
        var descriptors = TransporterDiscovery.FindTableTransporters<OldDataContext, NewDataContext>();
        Assert.DoesNotContain(descriptors, d => d.TransporterType == typeof(OtherContextTransporter));
    }
    
    [Fact]
    public void FindTableTransporters_DoesNotReturn_AbstractTransporters()
    {
        var descriptors = TransporterDiscovery.FindTableTransporters<OldDataContext, NewDataContext>();
        Assert.DoesNotContain(descriptors, d => d.TransporterType == typeof(AbstractTransporter));
    }

    [Fact]
    public void FindTableTransporters_DoesNotReturn_OpenGenericTransporters()
    {
        var descriptors = TransporterDiscovery.FindTableTransporters<OldDataContext, NewDataContext>();
        Assert.DoesNotContain(descriptors, d => d.TransporterType == typeof(GenericTransporter<>));
    }
}