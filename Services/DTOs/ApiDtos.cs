using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Services.DTOs;

public class CreateAppointmentApiRequest
{
    [Required]
    public int PetId { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    public DateTime AppointmentDateTime { get; set; }
}