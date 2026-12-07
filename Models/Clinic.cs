using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Address { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    [Required]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Required]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}