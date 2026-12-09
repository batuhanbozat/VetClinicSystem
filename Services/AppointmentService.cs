using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Services.DTOs;

namespace VetClinicSystem.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    // 1. Belirli bir hizmet ve gün için uygun hekim ve saatleri hesaplar
    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await _context.Services.FindAsync(serviceId);
        if (service == null) return new List<AvailableSlotDto>();

        var dayOfWeek = date.DayOfWeek;
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue);

        // Bu hizmeti verebilen veterinerleri, müsaitliklerini ve o günkü aktif randevularını çek
        var vets = await _context.Veterinarians
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Include(v => v.Appointments.Where(a =>
                a.AppointmentDateTime >= dayStart &&
                a.AppointmentDateTime <= dayEnd &&
                a.Status != AppointmentStatus.Rejected))
            .Where(v => v.Services.Any(s => s.Id == serviceId))
            .ToListAsync();

        var result = new List<AvailableSlotDto>();

        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(av => av.DayOfWeek == dayOfWeek)
                .OrderBy(av => av.StartTime)
                .ToList();

            var freeTimes = new List<string>();

            foreach (var av in dayAvailabilities)
            {
                var current = av.StartTime;
                while (current.AddMinutes(service.DurationMinutes) <= av.EndTime)
                {
                    var slotStart = date.ToDateTime(current);
                    var slotEnd = slotStart.AddMinutes(service.DurationMinutes);

                    // Geçmiş saatleri ele
                    if (slotStart > DateTime.Now)
                    {
                        bool hasConflict = vet.Appointments.Any(a =>
                        {
                            var existingStart = a.AppointmentDateTime;
                            var existingEnd = existingStart.AddMinutes(a.DurationMinutes);
                            return slotStart < existingEnd && slotEnd > existingStart;
                        });

                        if (!hasConflict)
                            freeTimes.Add(current.ToString("HH:mm"));
                    }

                    current = current.AddMinutes(30); // 30 dakikalık dilimlerle ilerle
                }
            }

            if (freeTimes.Any())
            {
                result.Add(new AvailableSlotDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianName = vet.FullName,
                    Specialties = vet.Specialties,
                    AvailableTimes = freeTimes
                });
            }
        }

        return result;
    }

    // 2. Çakışma ve müsaitlik kontrolü yaparak "Bekliyor" durumunda randevu oluşturur
    public async Task<ServiceResultDto> CreateAppointmentAsync(
        string ownerId, int petId, int serviceId, int veterinarianId, DateTime appointmentDateTime)
    {
        if (appointmentDateTime <= DateTime.Now)
            return new ServiceResultDto { Success = false, Message = "Geçmiş bir tarih ve saat için randevu alınamaz." };

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
        if (pet == null)
            return new ServiceResultDto { Success = false, Message = "Seçilen evcil hayvan bulunamadı veya size ait değil." };

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return new ServiceResultDto { Success = false, Message = "Seçilen hizmet bulunamadı." };

        var vet = await _context.Veterinarians
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet == null)
            return new ServiceResultDto { Success = false, Message = "Seçilen veteriner hekim bulunamadı." };

        if (!vet.Services.Any(s => s.Id == serviceId))
            return new ServiceResultDto { Success = false, Message = $"{vet.FullName}, '{service.Name}' hizmetini vermemektedir." };

        // Hekim müsaitlik kontrolü (hizmet süresi dahil)
        var reqStart = TimeOnly.FromDateTime(appointmentDateTime);
        var reqEnd = reqStart.AddMinutes(service.DurationMinutes);
        var isWithinAvailability = vet.Availabilities.Any(av =>
            av.DayOfWeek == appointmentDateTime.DayOfWeek &&
            reqStart >= av.StartTime &&
            reqEnd <= av.EndTime);

        if (!isWithinAvailability)
            return new ServiceResultDto { Success = false, Message = "Seçilen saat, veteriner hekimin çalışma/müsaitlik saatleri dışındadır." };

        // Çakışma kontrolü (hizmet süresi dahil)
        var newStart = appointmentDateTime;
        var newEnd = appointmentDateTime.AddMinutes(service.DurationMinutes);

        var dayStart = appointmentDateTime.Date;
        var dayEnd = dayStart.AddDays(1);

        var existingAppointments = await _context.Appointments
            .Where(a => a.VeterinarianId == veterinarianId &&
                        a.Status != AppointmentStatus.Rejected &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd)
            .ToListAsync();

        var conflict = existingAppointments.FirstOrDefault(a =>
        {
            var existingStart = a.AppointmentDateTime;
            var existingEnd = existingStart.AddMinutes(a.DurationMinutes);
            return newStart < existingEnd && newEnd > existingStart;
        });

        if (conflict != null)
        {
            var conflictEnd = conflict.AppointmentDateTime.AddMinutes(conflict.DurationMinutes);
            return new ServiceResultDto
            {
                Success = false,
                Message = $"Çakışma var: {vet.FullName} için {conflict.AppointmentDateTime:HH:mm}-{conflictEnd:HH:mm} arasında başka bir randevu bulunuyor."
            };
        }

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            AppointmentDateTime = appointmentDateTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return new ServiceResultDto
        {
            Success = true,
            Message = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.",
            CreatedId = appointment.Id
        };
    }

    // 3. Admin veya ilgili Veteriner randevuyu onaylar, reddeder veya muayene notuyla tamamlar
    public async Task<ServiceResultDto> UpdateAppointmentStatusAsync(
        int appointmentId, AppointmentStatus newStatus, string actingUserId, bool isAdmin, string? examinationNotes = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return new ServiceResultDto { Success = false, Message = "Randevu bulunamadı." };

        if (!isAdmin && appointment.Veterinarian?.UserId != actingUserId)
            return new ServiceResultDto { Success = false, Message = "Bu randevu üzerinde işlem yapma yetkiniz yok." };

        appointment.Status = newStatus;
        if (!string.IsNullOrWhiteSpace(examinationNotes))
            appointment.ExaminationNotes = examinationNotes;

        await _context.SaveChangesAsync();

        return new ServiceResultDto { Success = true, Message = $"Randevu durumu '{newStatus}' olarak güncellendi." };
    }

    // 4. Geçmiş ve yaklaşan aşı takvimini döner (MVC, REST API ve MCP için ortak)
    public async Task<List<PetVaccinationScheduleDto>> GetVaccinationScheduleAsync(
        string userId, string? petName = null, bool isAdminOrVet = false)
    {
        var query = _context.Pets
            .Include(p => p.Vaccinations)
            .AsQueryable();

        if (!isAdminOrVet)
            query = query.Where(p => p.OwnerId == userId);

        if (!string.IsNullOrWhiteSpace(petName))
            query = query.Where(p => p.Name.ToLower().Contains(petName.Trim().ToLower()));

        var pets = await query.ToListAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        return pets.Select(p => new PetVaccinationScheduleDto
        {
            PetId = p.Id,
            PetName = p.Name,
            Species = p.Species,
            PastVaccinations = p.Vaccinations
                .OrderByDescending(v => v.DateAdministered)
                .Select(v => new VaccinationItemDto
                {
                    VaccineName = v.VaccineName,
                    DateAdministered = v.DateAdministered,
                    NextDueDate = v.NextDueDate,
                    Notes = v.Notes
                }).ToList(),
            UpcomingVaccinations = p.Vaccinations
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new VaccinationItemDto
                {
                    VaccineName = v.VaccineName,
                    DateAdministered = v.DateAdministered,
                    NextDueDate = v.NextDueDate,
                    Notes = v.Notes
                }).ToList()
        }).ToList();
    }
}