namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Describes a registered table transporter.
/// </summary>
public sealed class TableTransporterDescriptor(Type transporterType, Type idType)
{
    public Type TransporterType { get; } = transporterType ?? throw new ArgumentNullException(nameof(transporterType));
    public Type IdType { get; } = idType ?? throw new ArgumentNullException(nameof(idType));
}