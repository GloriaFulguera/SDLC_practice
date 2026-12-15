using VeterinaryClinic.Application.Inventory.Dtos;

namespace VeterinaryClinic.Application.Inventory;

/// <summary>
/// Application service for Medication inventory CRUD and stock management.
/// </summary>
public interface IMedicationService
{
    /// <summary>
    /// Creates a new medication in the inventory.
    /// </summary>
    /// <param name="request">Medication details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created medication.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a medication with the same name already exists.
    /// The caller should map this to HTTP 409.
    /// </exception>
    Task<MedicationResponse> CreateAsync(CreateMedicationRequest request, CancellationToken ct = default);

    /// <summary>
    /// Returns a single medication by Id, regardless of its active status.
    /// </summary>
    /// <param name="id">Medication identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The medication response.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no medication exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task<MedicationResponse> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all active (<see cref="Domain.Inventory.Medication.IsActive"/> = true) medications.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<MedicationResponse>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Updates an existing medication's details. Null fields are ignored.
    /// </summary>
    /// <param name="id">Medication identifier.</param>
    /// <param name="request">Fields to update.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated medication.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no medication exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the new name conflicts with an existing medication.
    /// The caller should map this to HTTP 409.
    /// </exception>
    Task<MedicationResponse> UpdateAsync(Guid id, UpdateMedicationRequest request, CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes a medication from the inventory.
    /// </summary>
    /// <param name="id">Medication identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no medication exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adjusts the stock quantity by the given amount.
    /// A positive adjustment adds stock; a negative adjustment removes stock.
    /// </summary>
    /// <param name="id">Medication identifier.</param>
    /// <param name="adjustment">Amount to add (positive) or remove (negative).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated medication with the new stock level.</returns>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when no medication exists with the given Id.
    /// The caller should map this to HTTP 404.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the adjustment would cause stock to drop below zero.
    /// The caller should map this to HTTP 422.
    /// </exception>
    Task<MedicationResponse> AdjustStockAsync(Guid id, int adjustment, CancellationToken ct = default);
}
