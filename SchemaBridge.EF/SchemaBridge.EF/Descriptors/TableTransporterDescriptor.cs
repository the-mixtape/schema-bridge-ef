namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Descriptor for <see cref="Interfaces.ITableTransporter{TId,TOldContext,TNewContext}"/>.
/// </summary>
public sealed class TableTransporterDescriptor(Type transporterType, Type idType)
    : BaseTransporterDescriptor(transporterType, idType)
{
}