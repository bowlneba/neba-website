using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Compliance;

/// <summary>Ordered from least to most strict.</summary>
internal enum AuditSensitivity
{
    Public,
    Personal,
    Private
}

/// <summary>
/// Classifies each column of an entity type from the property that maps to it. A classification on
/// an owning navigation or complex property covers every column under it. A column missing from the
/// result matched no property, and its value must be dropped.
/// </summary>
internal static class AuditColumnClassification
{
    private static readonly ConcurrentDictionary<IEntityType, FrozenDictionary<string, AuditSensitivity>> Cache = new();

    public static IReadOnlyDictionary<string, AuditSensitivity> For(IEntityType entityType)
        => Cache.GetOrAdd(entityType, Build);

    private static FrozenDictionary<string, AuditSensitivity> Build(IEntityType entityType)
    {
        var columns = new Dictionary<string, AuditSensitivity>(StringComparer.Ordinal);

        Add(columns, entityType, StoreObjectIdentifier.Create(entityType, StoreObjectType.Table), OfOwnership(entityType));

        return columns.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static void Add(
        Dictionary<string, AuditSensitivity> columns,
        ITypeBase type,
        StoreObjectIdentifier? table,
        AuditSensitivity inherited)
    {
        foreach (var property in type.GetProperties())
        {
            var column = (table is { } identifier ? property.GetColumnName(identifier) : null)
                ?? property.GetColumnName();

            if (column is null)
            {
                continue;
            }

            // A shadow key is one EF adds itself. It takes no inherited classification, so a record
            // still says which owner a row belongs to. Any other shadow property inherits.
            var sensitivity = property.IsShadowProperty() && (property.IsKey() || property.IsForeignKey())
                ? AuditSensitivity.Public
                : Strictest(inherited, Of(property.PropertyInfo));

            columns[column] = columns.TryGetValue(column, out var existing)
                ? Strictest(existing, sensitivity)
                : sensitivity;
        }

        foreach (var complex in type.GetComplexProperties())
        {
            Add(columns, complex.ComplexType, table, Strictest(inherited, Of(complex.PropertyInfo)));
        }
    }

    private static AuditSensitivity OfOwnership(IEntityType entityType)
    {
        var result = AuditSensitivity.Public;

        for (var ownership = entityType.FindOwnership(); ownership is not null; ownership = ownership.PrincipalEntityType.FindOwnership())
        {
            result = Strictest(result, Of(ownership.PrincipalToDependent?.PropertyInfo));
        }

        return result;
    }

    private static AuditSensitivity Of(PropertyInfo? property)
    {
        if (property is null)
        {
            return AuditSensitivity.Public;
        }

        return property switch
        {
            _ when property.GetCustomAttribute<PrivateDataAttribute>() is not null => AuditSensitivity.Private,
            _ when property.GetCustomAttribute<PersonalDataAttribute>() is not null => AuditSensitivity.Personal,
            _ => AuditSensitivity.Public
        };
    }

    private static AuditSensitivity Strictest(AuditSensitivity first, AuditSensitivity second)
        => first > second ? first : second;
}