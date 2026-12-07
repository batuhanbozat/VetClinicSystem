using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Pet
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Species { get; set; } = string.Empty; // Kedi, Köpek, Kuş vb.

    [StringLength(80)]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    public DateOnly BirthDate { get; set; }

    [Range(0.1, 200)]
    public double WeightKg { get; set; }

    public string? PhotoUrl { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}