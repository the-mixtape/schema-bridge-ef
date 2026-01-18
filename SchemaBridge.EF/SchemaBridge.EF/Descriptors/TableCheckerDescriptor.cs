namespace SchemaBridge.EF.Descriptors;

/// <summary>
/// Descriptor for table checkers.
/// </summary>
public class TableCheckerDescriptor(Type checkerType)
{
    public Type CheckerType { get; } = checkerType ?? throw new ArgumentNullException(nameof(checkerType));
}