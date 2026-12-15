using VeterinaryClinic.Application.Inventory.Dtos;
using VeterinaryClinic.Domain.Inventory;

namespace VeterinaryClinic.Application.Inventory;

/// <summary>
/// Handles Medication inventory CRUD and stock adjustment operations.
/// Inactive medications are excluded from the default listing but remain
/// retrievable by Id for administrative and historical reference purposes.
/// </summary>
public sealed class MedicationService : IMedicationService
{
    private readonly IMedicationRepository _medicationRepository;

    public MedicationService(IMedicationRepository medicationRepository)
    {
        ArgumentNullException.ThrowIfNull(medicationRepository);
        _medicationRepository = medicationRepository;
    }

    /// <inheritdoc />
    public async Task<MedicationResponse> CreateAsync(CreateMedicationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Guard: medication name must be unique.
        var existing = await _medicationRepository.FindByNameAsync(request.Name, ct);
        if (existing is not null)
            throw new InvalidOperationException(
                $"A medication with the name '{request.Name}' already exists.");

        var medication = new Medication(
            request.Name,
            request.Description,
            request.Unit,
            request.CurrentStock,
            request.UnitPrice);

        await _medicationRepository.AddAsync(medication, ct);

        return MapToResponse(medication);
    }

    /// <inheritdoc />
    public async Task<MedicationResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var medication = await _medicationRepository.GetByIdAsync(id, ct);

        if (medication is null)
            throw new KeyNotFoundException($"Medication with Id '{id}' was not found.");

        return MapToResponse(medication);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MedicationResponse>> GetAllAsync(CancellationToken ct = default)
    {
        // Only active medications are returned by default.
        var medications = await _medicationRepository.GetAllActiveAsync(ct);
        return medications.Select(MapToResponse).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<MedicationResponse> UpdateAsync(
        Guid id,
        UpdateMedicationRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var medication = await _medicationRepository.GetByIdAsync(id, ct);
        if (medication is null)
            throw new KeyNotFoundException($"Medication with Id '{id}' was not found.");

        // Guard: if name is changing, ensure uniqueness.
        if (!string.IsNullOrWhiteSpace(request.Name) &&
            !string.Equals(request.Name, medication.Name, StringComparison.OrdinalIgnoreCase))
        {
            var conflicting = await _medicationRepository.FindByNameAsync(request.Name, ct);
            if (conflicting is not null)
                throw new InvalidOperationException(
                    $"A medication with the name '{request.Name}' already exists.");
        }

        // Apply partial updates — only non-null values are applied.
        if (!string.IsNullOrWhiteSpace(request.Name))
            medication.Name = request.Name;

        if (request.Description is not null)
            medication.Description = request.Description;

        if (!string.IsNullOrWhiteSpace(request.Unit))
            medication.Unit = request.Unit;

        if (request.CurrentStock.HasValue)
            medication.CurrentStock = request.CurrentStock.Value;

        if (request.UnitPrice.HasValue)
            medication.UnitPrice = request.UnitPrice.Value;

        if (request.IsActive.HasValue)
            medication.IsActive = request.IsActive.Value;

        await _medicationRepository.UpdateAsync(medication, ct);

        return MapToResponse(medication);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var medication = await _medicationRepository.GetByIdAsync(id, ct);
        if (medication is null)
            throw new KeyNotFoundException($"Medication with Id '{id}' was not found.");

        // Medication does not implement ISoftDeletable; RepositoryBase performs a physical delete.
        await _medicationRepository.DeleteAsync(id, ct);
    }

    /// <inheritdoc />
    public async Task<MedicationResponse> AdjustStockAsync(
        Guid id,
        int adjustment,
        CancellationToken ct = default)
    {
        var medication = await _medicationRepository.GetByIdAsync(id, ct);
        if (medication is null)
            throw new KeyNotFoundException($"Medication with Id '{id}' was not found.");

        var newStock = medication.CurrentStock + adjustment;
        if (newStock < 0)
            throw new InvalidOperationException(
                $"Stock adjustment of {adjustment} would result in negative stock " +
                $"(current: {medication.CurrentStock}). Stock cannot go below zero.");

        medication.CurrentStock = newStock;

        await _medicationRepository.UpdateAsync(medication, ct);

        return MapToResponse(medication);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static MedicationResponse MapToResponse(Medication medication) => new()
    {
        Id = medication.Id,
        Name = medication.Name,
        Description = medication.Description,
        Unit = medication.Unit,
        CurrentStock = medication.CurrentStock,
        UnitPrice = medication.UnitPrice,
        IsActive = medication.IsActive,
        CreatedAt = medication.CreatedAt,
        UpdatedAt = medication.UpdatedAt
    };
}
