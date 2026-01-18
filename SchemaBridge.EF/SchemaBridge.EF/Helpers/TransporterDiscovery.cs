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
    public static IReadOnlyList<TableTransporterDescriptor> FindTableTransporters<TOldContext, TNewContext>()
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTableTransporters<TOldContext, TNewContext>(AppDomain.CurrentDomain.GetAssemblies());

    public static IReadOnlyList<TableTransporterDescriptor> FindTableTransporters<TOldContext, TNewContext>(
        IEnumerable<Assembly> assemblies)
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTransportersCore(
            assemblies,
            typeof(ITableTransporter<,,>),
            typeof(TOldContext),
            typeof(TNewContext),
            (t, id) => new TableTransporterDescriptor(t, id));

    public static IReadOnlyList<UpdatedCacheTransporterDescriptor> FindUpdatedCacheTransporters<TOldContext,
        TNewContext>()
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindUpdatedCacheTransporters<TOldContext, TNewContext>(AppDomain.CurrentDomain.GetAssemblies());

    public static IReadOnlyList<UpdatedCacheTransporterDescriptor> FindUpdatedCacheTransporters<TOldContext,
        TNewContext>(
        IEnumerable<Assembly> assemblies)
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTransportersCore(
            assemblies,
            typeof(IUpdatedCacheTransporter<,,>),
            typeof(TOldContext),
            typeof(TNewContext),
            (t, id) => new UpdatedCacheTransporterDescriptor(t, id));

    public static IReadOnlyList<RemovedCacheTransporterDescriptor> FindRemovedCacheTransporters<TOldContext,
        TNewContext>()
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindRemovedCacheTransporters<TOldContext, TNewContext>(AppDomain.CurrentDomain.GetAssemblies());

    public static IReadOnlyList<RemovedCacheTransporterDescriptor> FindRemovedCacheTransporters<TOldContext,
        TNewContext>(
        IEnumerable<Assembly> assemblies)
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTransportersCore(
            assemblies,
            typeof(IRemovedCacheTransporter<,,>),
            typeof(TOldContext),
            typeof(TNewContext),
            (t, id) => new RemovedCacheTransporterDescriptor(t, id));

    public static IReadOnlyList<TableCheckerDescriptor> FindTableCheckers<TOldContext, TNewContext>()
        where TOldContext : DbContext
        where TNewContext : DbContext
        => FindTableCheckers<TOldContext, TNewContext>(AppDomain.CurrentDomain.GetAssemblies());

    public static IReadOnlyList<TableCheckerDescriptor> FindTableCheckers<TOldContext, TNewContext>(
        IEnumerable<Assembly> assemblies)
        where TOldContext : DbContext
        where TNewContext : DbContext
    {
        var result = new List<TableCheckerDescriptor>();
        var checkerInterface = typeof(ITableChecker<,>).MakeGenericType(typeof(TOldContext), typeof(TNewContext));

        foreach (var type in EnumerateTypesSafe(assemblies))
        {
            if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters)
                continue;

            if (checkerInterface.IsAssignableFrom(type))
                result.Add(new TableCheckerDescriptor(type));
        }

        return result;
    }

    private static IReadOnlyList<TDescriptor> FindTransportersCore<TDescriptor>(
        IEnumerable<Assembly> assemblies,
        Type openGenericInterface,
        Type oldContextType,
        Type newContextType,
        Func<Type, Type, TDescriptor> factory)
    {
        var result = new List<TDescriptor>();

        foreach (var type in EnumerateTypesSafe(assemblies))
        {
            if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters)
                continue;

            foreach (var @interface in type.GetInterfaces())
            {
                if (!@interface.IsGenericType)
                    continue;

                if (@interface.GetGenericTypeDefinition() != openGenericInterface)
                    continue;

                var args = @interface.GetGenericArguments();
                // <TId, TOldContext, TNewContext>
                if (args.Length == 3 && args[1] == oldContextType && args[2] == newContextType)
                {
                    result.Add(factory(type, args[0]));
                    break;
                }
            }
        }

        return result;
    }

    private static IEnumerable<Type> EnumerateTypesSafe(IEnumerable<Assembly> assemblies)
    {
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
                yield return type;
        }
    }
}