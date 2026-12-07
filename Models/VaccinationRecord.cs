using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required, StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly DateAdministered { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}