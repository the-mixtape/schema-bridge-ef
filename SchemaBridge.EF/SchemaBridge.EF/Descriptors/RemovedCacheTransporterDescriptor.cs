namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Descriptor for <see cref="Interfaces.IRemovedCacheTransporter{TId,TOldContext,TNewContext}"/>.
/// </summary>
public sealed class RemovedCacheTransporterDescriptor(Type transporterType, Type idType)
    : BaseTransporterDescriptor(transporterType, idType)
{
}