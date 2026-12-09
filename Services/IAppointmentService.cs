using VetClinicSystem.Models;
using VetClinicSystem.Services.DTOs;

namespace VetClinicSystem.Services;

public interface IAppointmentService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date);

    Task<ServiceResultDto> CreateAppointmentAsync(
        string ownerId,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime appointmentDateTime);

    Task<ServiceResultDto> UpdateAppointmentStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string actingUserId,
        bool isAdmin,
        string? examinationNotes = null);

    Task<List<PetVaccinationScheduleDto>> GetVaccinationScheduleAsync(
        string userId,
        string? petName = null,
        bool isAdminOrVet = false);
}