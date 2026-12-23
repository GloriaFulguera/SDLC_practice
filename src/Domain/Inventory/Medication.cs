using VeterinaryClinic.Domain.Common;

namespace VeterinaryClinic.Domain.Inventory;

/// <summary>
/// Represents a medication in the clinic's inventory.
/// Tracks current stock levels and pricing so that veterinarians can reference
/// medications when creating appointment line items or prescriptions.
/// </summary>
public sealed class Medication : EntityBase
{
    // ── EF Core materialisation constructor ──────────────────────────────────
    private Medication()
    {
        Name = string.Empty;
        Description = string.Empty;
        Unit = string.Empty;
    }

    /// <summary>
    /// Creates a new medication inventory entry.
    /// </summary>
    /// <param name="name">Unique medication name. Must not be empty.</param>
    /// <param name="description">Description of the medication and its indications.</param>
    /// <param name="unit">Unit of measure, e.g. "mg", "tablet", "ml". Must not be empty.</param>
    /// <param name="currentStock">Initial stock quantity. Must be non-negative.</param>
    /// <param name="unitPrice">Price per unit. Must be non-negative.</param>
    public Medication(
        string name,
        string description,
        string unit,
        int currentStock,
        decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));
        ArgumentException.ThrowIfNullOrWhiteSpace(unit, nameof(unit));
        ArgumentOutOfRangeException.ThrowIfNegative(currentStock, nameof(currentStock));
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice, nameof(unitPrice));

        Name = name;
        Description = description;
        Unit = unit;
        CurrentStock = currentStock;
        UnitPrice = unitPrice;
        IsActive = true;
    }

    // ── Properties ────────────────────────────────────────────────────────────
    /// <summary>Unique medication name used for identification and search.</summary>
    public string Name { get; set; }

    /// <summary>Description of the medication, its purpose, and common indications.</summary>
    public string Description { get; set; }

    /// <summary>Unit of measure, e.g. "mg", "tablet", "ml", "vial".</summary>
    public string Unit { get; set; }

    /// <summary>Quantity currently available in stock. Must not go below zero.</summary>
    public int CurrentStock { get; set; }

    /// <summary>Price charged per unit when added to an appointment line item.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Whether the medication is available for use. Inactive medications are excluded
    /// from default inventory listings but are retained for historical reference.
    /// </summary>
    public bool IsActive { get; set; }
}
