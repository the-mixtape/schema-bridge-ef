using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Descriptors;
using SchemaBridge.EF.Interfaces;

namespace SchemaBridge.EF.Helpers;

/// <summary>
/// Provides discovery helpers for transporters.
/// </summary>
public static class TransporterDiscovery
{
    /// <summary>
    /// Finds all table transporters for the given DbContext pair in all loaded assemblies.
    /// </summary>
    public static IReadOnlyList<TableTransporterDescriptor> FindTableTransporters<TOldContext, TNewContext>()
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTableTransporters<TOldContext, TNewContext>(AppDomain.CurrentDomain.GetAssemblies());

    /// <summary>
    /// Finds all table transporters for the given DbContext pair in the specified assemblies.
    /// </summary>
    public static IReadOnlyList<TableTransporterDescriptor> FindTableTransporters<TOldContext, TNewContext>(
        IEnumerable<Assembly> assemblies)
        where TOldContext : DbContext
        where TNewContext : DbContext
    {
        var result = new List<TableTransporterDescriptor>();
        var transporterInterface = typeof(ITableTransporter<,,>);

        foreach (var assembly in assemblies)
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t != null)!.Cast<Type>().ToArray();
            }

            foreach (var type in types)
            {
                if (type.IsAbstract || type.IsInterface)
                    continue;
                if (type.ContainsGenericParameters)
                    continue;

                foreach (var @interface in type.GetInterfaces())
                {
                    if (!@interface.IsGenericType)
                        continue;

                    if (@interface.GetGenericTypeDefinition() != transporterInterface)
                        continue;

                    var args = @interface.GetGenericArguments();
                    // ITableTransporter<TId, TOldContext, TNewContext>
                    if (args[1] == typeof(TOldContext) && args[2] == typeof(TNewContext))
                    {
                        var idType = args[0];
                        result.Add(new TableTransporterDescriptor(type, idType));
                        break;
                    }
                }
            }
        }

        return result;
    }
}