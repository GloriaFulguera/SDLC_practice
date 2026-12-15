using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Inventory.Dtos;

/// <summary>
/// Request payload for <c>PATCH /medications/{id}/stock</c>.
/// A positive <see cref="Adjustment"/> adds stock; a negative value removes stock.
/// The resulting stock cannot go below zero.
/// </summary>
public sealed class AdjustStockRequest
{
    [Required]
    [Range(int.MinValue, int.MaxValue, ErrorMessage = "Adjustment must be a valid integer.")]
    public int Adjustment { get; init; }
}
