using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Application.Appointments.Dtos;
using VeterinaryClinic.Application.Auth.Dtos;
using VeterinaryClinic.Application.MedicalRecords.Dtos;
using VeterinaryClinic.Application.Prescriptions.Dtos;
using VeterinaryClinic.Domain.Appointments;
using VeterinaryClinic.Domain.Users;

namespace UnitTests;

/// <summary>
/// Regression tests for DTO validation attributes.
/// Uses <see cref="Validator.TryValidateObject"/> directly so no HTTP stack is needed.
/// </summary>
[Trait("Category", "Unit")]
public class RequestValidationTests
{
    private static bool Validate(object obj, out IList<ValidationResult> results)
    {
        results = new List<ValidationResult>();
        return Validator.TryValidateObject(obj, new ValidationContext(obj), results, true);
    }

    // ── BUG-001: CreateMedicalRecordRequest.VeterinarianId ───────────────────

    [Fact]
    public void CreateMedicalRecordRequest_NullVeterinarianId_FailsRequiredValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = null,
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.VeterinarianId)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_ValidVeterinarianId_PassesValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out _);

        Assert.True(isValid);
    }

    // ── BUG-001: CreatePrescriptionRequest.VeterinarianId ────────────────────

    [Fact]
    public void CreatePrescriptionRequest_NullVeterinarianId_FailsRequiredValidation()
    {
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = null,
            Items = new[] { new CreatePrescriptionItemRequest
            {
                MedicationName = "Med",
                Dosage = "1mg",
                Frequency = "Once daily",
                DurationDays = 7
            }}
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreatePrescriptionRequest.VeterinarianId)));
    }

    [Fact]
    public void CreatePrescriptionRequest_ValidVeterinarianId_PassesValidation()
    {
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Items = new[] { new CreatePrescriptionItemRequest
            {
                MedicationName = "Med",
                Dosage = "1mg",
                Frequency = "Once daily",
                DurationDays = 7
            }}
        };

        var isValid = Validate(request, out _);

        Assert.True(isValid);
    }

    // ── BUG-002: RegisterRequest.Role enum validation ─────────────────────────

    [Fact]
    public void RegisterRequest_OutOfRangeRole_FailsEnumValidation()
    {
        var request = new RegisterRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            Password = "Password1!",
            Role = (Role)99
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Role)));
    }

    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.Veterinarian)]
    [InlineData(Role.PetOwner)]
    public void RegisterRequest_ValidRole_PassesValidation(Role role)
    {
        var request = new RegisterRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            Password = "Password1!",
            Role = role
        };

        var isValid = Validate(request, out _);

        Assert.True(isValid);
    }

    // ── BUG-003: AddLineItemRequest.Type enum validation ─────────────────────

    [Fact]
    public void AddLineItemRequest_OutOfRangeType_FailsEnumValidation()
    {
        var request = new AddLineItemRequest
        {
            Description = "Test",
            Type = (LineItemType)99,
            UnitPrice = 10m,
            Quantity = 1
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddLineItemRequest.Type)));
    }

    [Theory]
    [InlineData(LineItemType.Service)]
    [InlineData(LineItemType.Medication)]
    public void AddLineItemRequest_ValidType_PassesValidation(LineItemType type)
    {
        var request = new AddLineItemRequest
        {
            Description = "Test",
            Type = type,
            UnitPrice = 10m,
            Quantity = 1
        };

        var isValid = Validate(request, out _);

        Assert.True(isValid);
    }

    // ── CreateMedicalRecordRequest field validation ───────────────────────────

    [Fact]
    public void CreateMedicalRecordRequest_EmptyAnamnesis_FailsRequiredValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "",
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.Anamnesis)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_AnamnesisExceedsMaxLength_FailsValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = new string('x', 4001),
            Diagnosis = "Diagnosis",
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.Anamnesis)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_EmptyDiagnosis_FailsRequiredValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "",
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.Diagnosis)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_DiagnosisExceedsMaxLength_FailsValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = new string('x', 2001),
            TreatmentPlan = "Treatment"
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.Diagnosis)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_EmptyTreatmentPlan_FailsRequiredValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = ""
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.TreatmentPlan)));
    }

    [Fact]
    public void CreateMedicalRecordRequest_TreatmentPlanExceedsMaxLength_FailsValidation()
    {
        var request = new CreateMedicalRecordRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Anamnesis = "History",
            Diagnosis = "Diagnosis",
            TreatmentPlan = new string('x', 4001)
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateMedicalRecordRequest.TreatmentPlan)));
    }

    // ── CreatePrescriptionRequest items validation ────────────────────────────

    [Fact]
    public void CreatePrescriptionRequest_EmptyItems_FailsMinLengthValidation()
    {
        var request = new CreatePrescriptionRequest
        {
            VeterinarianId = Guid.NewGuid(),
            Items = Array.Empty<CreatePrescriptionItemRequest>()
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreatePrescriptionRequest.Items)));
    }

    // ── CreatePrescriptionItemRequest DurationDays validation ─────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreatePrescriptionItemRequest_NonPositiveDurationDays_FailsRangeValidation(int days)
    {
        var request = new CreatePrescriptionItemRequest
        {
            MedicationName = "Med",
            Dosage = "1mg",
            Frequency = "Once daily",
            DurationDays = days
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreatePrescriptionItemRequest.DurationDays)));
    }

    // ── AddLineItemRequest additional validation ──────────────────────────────

    [Fact]
    public void AddLineItemRequest_ZeroType_FailsEnumValidation()
    {
        var request = new AddLineItemRequest
        {
            Description = "Test",
            Type = (LineItemType)0,
            UnitPrice = 10m,
            Quantity = 1
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddLineItemRequest.Type)));
    }

    [Fact]
    public void AddLineItemRequest_NegativeUnitPrice_FailsRangeValidation()
    {
        var request = new AddLineItemRequest
        {
            Description = "Test",
            Type = LineItemType.Service,
            UnitPrice = -1m,
            Quantity = 1
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddLineItemRequest.UnitPrice)));
    }

    [Fact]
    public void AddLineItemRequest_ZeroQuantity_FailsRangeValidation()
    {
        var request = new AddLineItemRequest
        {
            Description = "Test",
            Type = LineItemType.Service,
            UnitPrice = 10m,
            Quantity = 0
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddLineItemRequest.Quantity)));
    }

    [Fact]
    public void AddLineItemRequest_EmptyDescription_FailsRequiredValidation()
    {
        var request = new AddLineItemRequest
        {
            Description = "",
            Type = LineItemType.Service,
            UnitPrice = 10m,
            Quantity = 1
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AddLineItemRequest.Description)));
    }

    // ── RegisterRequest additional validation ─────────────────────────────────

    [Fact]
    public void RegisterRequest_ZeroRole_FailsEnumValidation()
    {
        var request = new RegisterRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            Password = "Password1!",
            Role = (Role)0
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Role)));
    }

    [Fact]
    public void RegisterRequest_InvalidEmail_FailsEmailValidation()
    {
        var request = new RegisterRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "not-an-email",
            Password = "Password1!",
            Role = Role.Veterinarian
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
    }

    [Fact]
    public void RegisterRequest_ShortPassword_FailsMinLengthValidation()
    {
        var request = new RegisterRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            Password = "abc",
            Role = Role.Veterinarian
        };

        var isValid = Validate(request, out var results);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RegisterRequest.Password)));
    }
}
