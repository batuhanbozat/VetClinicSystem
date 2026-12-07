using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Veterinarian
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Specialties { get; set; } = string.Empty; // Örn: "Küçük Hayvan, Cerrahi"

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Veterinerin sisteme giriş yapıp kendi randevularını yönetmesi için Identity bağlantısı
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}