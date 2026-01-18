namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Descriptor for <see cref="Interfaces.IUpdatedCacheTransporter{TId,TOldContext,TNewContext}"/>.
/// </summary>
public sealed class UpdatedCacheTransporterDescriptor(Type transporterType, Type idType)
    : BaseTransporterDescriptor(transporterType, idType)
{
}