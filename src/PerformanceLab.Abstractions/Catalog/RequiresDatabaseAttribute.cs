namespace PerformanceLab.Abstractions.Catalog;

/// <summary>
/// Marks a BenchmarkDotNet class that needs the local PostgreSQL lab. Runners skip it when the database is unreachable.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequiresDatabaseAttribute : Attribute
{
}
