namespace VeterinaryClinic.Application.Inventory.Dtos;

/// <summary>
/// Read model returned by medication endpoints.
/// </summary>
public sealed class MedicationResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public int CurrentStock { get; init; }
    public decimal UnitPrice { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
