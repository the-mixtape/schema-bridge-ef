namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Base descriptor for transporters with an identifier type.
/// </summary>
public class BaseTransporterDescriptor(Type transporterType, Type idType)
{
    public Type TransporterType { get; } = transporterType ?? throw new ArgumentNullException(nameof(transporterType));
    public Type IdType { get; } = idType ?? throw new ArgumentNullException(nameof(idType));
}