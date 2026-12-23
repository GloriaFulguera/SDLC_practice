using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Inventory;

namespace VeterinaryClinic.Application.Inventory;

/// <summary>
/// Repository for <see cref="Medication"/> persistence and inventory-specific queries.
/// </summary>
public interface IMedicationRepository : IRepository<Medication>
{
    /// <summary>
    /// Finds a medication by its unique name.
    /// Returns <c>null</c> if no medication with that name exists.
    /// </summary>
    Task<Medication?> FindByNameAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Returns all medications with <see cref="Medication.IsActive"/> set to <c>true</c>.
    /// </summary>
    Task<IReadOnlyList<Medication>> GetAllActiveAsync(CancellationToken ct = default);
}
