namespace VeterinaryClinic.Domain.Common;

/// <summary>
/// Marks an entity as soft-deletable. Soft-deleted entities are excluded from
/// default queries via a global EF Core query filter but their data remains
/// intact for historical records.
/// </summary>
public interface ISoftDeletable
{
    /// <summary>True when the entity has been logically deleted.</summary>
    bool IsDeleted { get; set; }

    /// <summary>Timestamp of when the entity was soft-deleted. Null while active.</summary>
    DateTimeOffset? DeletedAt { get; set; }
}
