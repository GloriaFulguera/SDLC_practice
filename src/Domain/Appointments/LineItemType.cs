namespace VeterinaryClinic.Domain.Appointments;

/// <summary>Classifies a billable line item attached to an appointment.</summary>
public enum LineItemType
{
    /// <summary>A veterinary service performed (e.g., consultation, surgery, X-ray).</summary>
    Service = 1,

    /// <summary>A medication dispensed or administered during the appointment.</summary>
    Medication = 2,
}
