namespace VeterinaryClinic.Domain.Common;

/// <summary>
/// Base class for all domain entities. Provides a stable Guid identity and
/// audit timestamps. Identity is generated at construction time so the
/// entity can be referenced before it is persisted.
/// </summary>
public abstract class EntityBase
{
    /// <summary>Stable Guid primary key. Generated on construction.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>UTC timestamp set when the row is first inserted.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>UTC timestamp updated on every mutation.</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}
