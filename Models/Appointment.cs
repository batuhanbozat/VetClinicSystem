using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Models;

public enum AppointmentStatus
{
    Pending,    // Bekliyor
    Approved,   // Onaylandı
    Rejected,   // Reddedildi
    Completed   // Tamamlandı
}

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Required]
    public DateTime AppointmentDateTime { get; set; }

    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(1000)]
    public string? ExaminationNotes { get; set; }
}