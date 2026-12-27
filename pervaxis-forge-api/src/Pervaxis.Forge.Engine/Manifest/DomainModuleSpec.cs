namespace Pervaxis.Forge.Engine.Manifest;

/// <summary>
/// Specification for a domain module to be generated in a REST API print.
/// Each domain module generates an entity model, EF configuration, and migration.
/// Only applicable when ServiceType == RestApi AND MultiTenancy == true.
/// </summary>
public sealed record DomainModuleSpec
{
    /// <summary>
    /// Singular entity name in PascalCase (e.g., "Product", "Customer", "Order").
    /// Used for class names, property names, and namespace segments.
    /// Must be unique within the manifest's domainModules collection.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Plural form in PascalCase (e.g., "Products", "Customers", "Orders").
    /// Used for DbSet names, table names (converted to snake_case), and migration class names.
    /// Must be unique within the manifest's domainModules collection.
    /// </summary>
    public required string PluralName { get; init; }

    /// <summary>
    /// All columns/properties for this entity.
    /// Every field except Id, TenantId, CreatedAt, UpdatedAt must be explicitly defined.
    /// (Id, TenantId, CreatedAt, UpdatedAt are automatically added by the generator.)
    /// At least one field is required.
    /// </summary>
    public required IReadOnlyList<FieldSpec> Fields { get; init; }

    /// <summary>
    /// Optional indexes (unique and regular) to create on this table.
    /// Unique indexes are typically used for natural keys (e.g., Sku, Email).
    /// </summary>
    public IReadOnlyList<IndexSpec> Indexes { get; init; } = [];

    /// <summary>
    /// Optional description used in generated comments and documentation.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Optional ordering hint for migration sequencing.
    /// When multiple domain modules are specified, migrations are ordered by this value (ascending).
    /// Lower values migrate first. If not specified, defaults to 0.
    /// Used to handle dependencies: e.g., Tenant (Order: 0) before TenantCompanyLink (Order: 1).
    /// Must be non-negative integer.
    /// </summary>
    public int Order { get; init; } = 0;
}

/// <summary>
/// Specification for a single column/property in a domain module entity.
/// </summary>
public sealed record FieldSpec
{
    /// <summary>
    /// Property/column name in PascalCase (e.g., "Sku", "Status", "Price").
    /// Must be unique within the entity's fields.
    /// Must not be a reserved word (Id, TenantId, CreatedAt, UpdatedAt).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// C# type as a string (e.g., "string", "int", "decimal", "DateTime", "bool", "Guid").
    /// Supported types: string, int, long, decimal, bool, DateTime, DateTimeOffset, Guid, byte[].
    /// Will be mapped to the appropriate PostgreSQL type during generation.
    /// </summary>
    public required string CSharpType { get; init; }

    /// <summary>
    /// Whether this field is required (not nullable).
    /// Defaults to true. Set to false for optional fields.
    /// </summary>
    public bool Required { get; init; } = true;

    /// <summary>
    /// For string fields: maximum length constraint (e.g., 50, 200, 1000).
    /// Ignored for non-string types.
    /// </summary>
    public int? MaxLength { get; init; }

    /// <summary>
    /// For decimal type: total number of digits (precision).
    /// Example: decimal with precision=18, scale=2 → numeric(18,2).
    /// Ignored for non-decimal types.
    /// </summary>
    public int? Precision { get; init; }

    /// <summary>
    /// For decimal type: number of digits to the right of the decimal point (scale).
    /// Example: decimal with precision=18, scale=2 → numeric(18,2).
    /// Ignored for non-decimal types.
    /// </summary>
    public int? Scale { get; init; }

    /// <summary>
    /// Optional default value for this column.
    /// Should be a valid PostgreSQL literal or constant (e.g., "Active", 0, true, 'NOW()').
    /// Will be inserted as-is into the migration, so must be properly quoted/escaped.
    /// </summary>
    public string? Default { get; init; }
}

/// <summary>
/// Specification for an index on a domain module table.
/// </summary>
public sealed record IndexSpec
{
    /// <summary>
    /// Column names to include in this index.
    /// Must have at least one column name.
    /// Column names must match field names defined in the entity.
    /// Order matters for multi-column indexes.
    /// </summary>
    public required IReadOnlyList<string> Columns { get; init; }

    /// <summary>
    /// Whether this is a unique index (UNIQUE constraint).
    /// Set to true for natural keys (e.g., Sku).
    /// Set to false for regular query performance indexes.
    /// </summary>
    public bool IsUnique { get; init; }
}
