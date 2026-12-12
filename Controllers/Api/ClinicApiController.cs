using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Services;
using VetClinicSystem.Services.DTOs;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api")]
public class ClinicApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public ClinicApiController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // 1. Hizmetleri listele (LINQ ile isim ve fiyat aralığı filtreleme)
    // Örnek: GET /api/services?search=Aşı&maxPrice=1000
    [HttpGet("services")]
    public async Task<IActionResult> GetServices([FromQuery] string? search, [FromQuery] decimal? maxPrice)
    {
        var query = _context.Services.Include(s => s.Clinic).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.ToLower().Contains(search.Trim().ToLower()));

        if (maxPrice.HasValue)
            query = query.Where(s => s.Price <= maxPrice.Value);

        var list = await query
            .OrderBy(s => s.Price)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.DurationMinutes,
                s.Price,
                ClinicName = s.Clinic != null ? s.Clinic.Name : null
            })
            .ToListAsync();

        return Ok(list);
    }

    // 2. Veteriner hekimleri listele (LINQ ile uzmanlık veya hizmete göre filtreleme)
    // Örnek: GET /api/veterinarians?specialty=Dahiliye
    [HttpGet("veterinarians")]
    public async Task<IActionResult> GetVeterinarians([FromQuery] string? specialty, [FromQuery] int? serviceId)
    {
        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Services)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(v => v.Specialties.ToLower().Contains(specialty.Trim().ToLower()));

        if (serviceId.HasValue)
            query = query.Where(v => v.Services.Any(s => s.Id == serviceId.Value));

        var list = await query
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                v.Id,
                v.FullName,
                v.Specialties,
                ClinicName = v.Clinic != null ? v.Clinic.Name : null,
                Services = v.Services.Select(s => new { s.Id, s.Name }).ToList()
            })
            .ToListAsync();

        return Ok(list);
    }

    // 3. Uygun hekim ve boş saatleri getir (Ortak servis katmanı)
    // Örnek: GET /api/appointments/available?serviceId=1&date=2026-12-14
    [HttpGet("appointments/available")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] int serviceId, [FromQuery] DateOnly date)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        return Ok(slots);
    }

    // 4. Giriş yapan kullanıcının (veya rolüne göre) randevularını getir
    // Örnek: GET /api/appointments?status=Pending
    [Authorize]
    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] AppointmentStatus? status)
    {
        var query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            // Admin tüm randevuları görür
        }
        else if (User.IsInRole("Veteriner"))
        {
            query = query.Where(a => a.Veterinarian!.UserId == CurrentUserId);
        }
        else
        {
            query = query.Where(a => a.Pet!.OwnerId == CurrentUserId);
        }

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        var list = await query
            .OrderByDescending(a => a.AppointmentDateTime)
            .Select(a => new
            {
                a.Id,
                a.AppointmentDateTime,
                a.DurationMinutes,
                a.Price,
                Status = a.Status.ToString(),
                PetName = a.Pet != null ? a.Pet.Name : null,
                ServiceName = a.Service != null ? a.Service.Name : null,
                VeterinarianName = a.Veterinarian != null ? a.Veterinarian.FullName : null,
                a.ExaminationNotes
            })
            .ToListAsync();

        return Ok(list);
    }

    // 5. API üzerinden randevu oluştur (Çakışma kontrolü ortak servisten gelir)
    // Örnek: POST /api/appointments
    [Authorize]
    [HttpPost("appointments")]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentApiRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _appointmentService.CreateAppointmentAsync(
            CurrentUserId,
            request.PetId,
            request.ServiceId,
            request.VeterinarianId,
            request.AppointmentDateTime);

        if (!result.Success)
            return BadRequest(new { error = result.Message });

        return Created($"/api/appointments", new { id = result.CreatedId, message = result.Message });
    }

    // 6. Aşı takvimi (Geçmiş ve yaklaşan aşılar - Ortak servis katmanı)
    // Örnek: GET /api/vaccinations?petName=Pamuk
    [Authorize]
    [HttpGet("vaccinations")]
    public async Task<IActionResult> GetVaccinations([FromQuery] string? petName)
    {
        var isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");
        var schedule = await _appointmentService.GetVaccinationScheduleAsync(CurrentUserId, petName, isAdminOrVet);
        return Ok(schedule);
    }
}