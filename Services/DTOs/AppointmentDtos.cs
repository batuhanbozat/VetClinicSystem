namespace VetClinicSystem.Services.DTOs;

public class AvailableSlotDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public List<string> AvailableTimes { get; set; } = new(); // Örn: ["09:00", "09:30", "10:00"]
}

public class ServiceResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? CreatedId { get; set; }
}

public class VaccinationItemDto
{
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly DateAdministered { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
}

public class PetVaccinationScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
    public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
}