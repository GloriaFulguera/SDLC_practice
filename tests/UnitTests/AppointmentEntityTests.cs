using VeterinaryClinic.Domain.Appointments;

namespace UnitTests;

[Trait("Category", "Unit")]
public class AppointmentEntityTests
{
    // ── TotalAmount ───────────────────────────────────────────────────────────

    [Fact]
    public void TotalAmount_NoLineItems_ReturnsZero()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(0m, appointment.TotalAmount);
    }

    [Fact]
    public void TotalAmount_WithMultipleLineItems_ReturnsSumOfAllAmounts()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        // 50.00 × 1 = 50.00
        appointment.LineItems.Add(new AppointmentLineItem(appointment.Id, "Consultation", LineItemType.Service, 50.00m, 1));
        // 12.50 × 2 = 25.00
        appointment.LineItems.Add(new AppointmentLineItem(appointment.Id, "Amoxicillin 250 mg", LineItemType.Medication, 12.50m, 2));

        Assert.Equal(75.00m, appointment.TotalAmount);
    }

    [Fact]
    public void TotalAmount_AfterRemovingLineItem_ReflectsRemainingItems()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        var item1 = new AppointmentLineItem(appointment.Id, "Service A", LineItemType.Service, 100m, 1);
        var item2 = new AppointmentLineItem(appointment.Id, "Service B", LineItemType.Service, 40m, 1);

        appointment.LineItems.Add(item1);
        appointment.LineItems.Add(item2);
        Assert.Equal(140m, appointment.TotalAmount);

        appointment.LineItems.Remove(item2);

        Assert.Equal(100m, appointment.TotalAmount);
    }

    // ── LineItem.Amount ───────────────────────────────────────────────────────

    [Fact]
    public void LineItemAmount_IsUnitPriceTimesQuantity()
    {
        var item = new AppointmentLineItem(Guid.NewGuid(), "X-Ray", LineItemType.Service, 75.00m, 3);

        Assert.Equal(225.00m, item.Amount);
    }

    [Fact]
    public void LineItemAmount_WithUnitQuantity_EqualsUnitPrice()
    {
        var item = new AppointmentLineItem(Guid.NewGuid(), "Blood test", LineItemType.Service, 35.00m, 1);

        Assert.Equal(35.00m, item.Amount);
    }

    // ── Appointment constructor defaults ──────────────────────────────────────

    [Fact]
    public void NewAppointment_DefaultsToScheduledStatus()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    [Fact]
    public void NewAppointment_WithNullNotes_SetsNotesToEmptyString()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, null);

        Assert.Equal(string.Empty, appointment.Notes);
    }

    // ── Recalculate ───────────────────────────────────────────────────────────

    [Fact]
    public void Recalculate_SetsUpdatedAtToCurrentUtcTime()
    {
        var appointment = new Appointment(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        // UpdatedAt defaults to DateTimeOffset.MinValue (unset)
        var beforeRecalculate = DateTimeOffset.UtcNow;

        appointment.Recalculate();

        Assert.True(appointment.UpdatedAt >= beforeRecalculate);
    }

    // ── LineItem guard validation ─────────────────────────────────────────────

    [Fact]
    public void LineItem_WithWhitespaceDescription_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new AppointmentLineItem(Guid.NewGuid(), "   ", LineItemType.Service, 10m, 1));
    }

    [Fact]
    public void LineItem_WithZeroQuantity_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AppointmentLineItem(Guid.NewGuid(), "Service", LineItemType.Service, 10m, 0));
    }

    [Fact]
    public void LineItem_WithNegativeQuantity_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AppointmentLineItem(Guid.NewGuid(), "Service", LineItemType.Service, 10m, -1));
    }

    [Fact]
    public void LineItem_WithNegativeUnitPrice_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AppointmentLineItem(Guid.NewGuid(), "Service", LineItemType.Service, -0.01m, 1));
    }

    [Fact]
    public void LineItem_WithZeroUnitPrice_IsAllowed()
    {
        // Zero-price items (e.g. free preventive care) are legitimate
        var item = new AppointmentLineItem(Guid.NewGuid(), "Free vaccine", LineItemType.Service, 0m, 1);

        Assert.Equal(0m, item.Amount);
    }

    // ── AppointmentStatus has exactly 9 values ────────────────────────────────

    [Fact]
    public void AppointmentStatus_HasExactlyNineValues()
    {
        var values = Enum.GetValues<AppointmentStatus>();

        Assert.Equal(9, values.Length);
    }

    [Fact]
    public void AppointmentStatus_ContainsAllExpectedValues()
    {
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.Scheduled));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.CheckedIn));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.InProgress));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.OnHold));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.WaitingForResults));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.Ready));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.Paid));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.Closed));
        Assert.True(Enum.IsDefined(typeof(AppointmentStatus), AppointmentStatus.Cancelled));
    }
}
