using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Randevu Listesi (Role göre filtrelenir)
    public async Task<IActionResult> Index()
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

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        return View(appointments);
    }

    // Randevu Alma Sayfası
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var myPets = await _context.Pets
            .Where(p => p.OwnerId == CurrentUserId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        if (!myPets.Any())
        {
            TempData["Error"] = "Randevu alabilmek için önce en az bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        ViewBag.Pets = new SelectList(myPets, "Id", "Name");
        ViewBag.Services = new SelectList(await _context.Services.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
        return View();
    }

    // AJAX: Seçilen hizmet ve tarih için uygun hekim ve saatleri JSON döner
    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateOnly date)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        return Json(slots);
    }

    // Randevu Oluşturma (Çakışma ve müsaitlik kontrolü IAppointmentService içinde)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, int serviceId, int veterinarianId, DateOnly date, string time)
    {
        if (!TimeOnly.TryParse(time, out var parsedTime))
        {
            TempData["Error"] = "Lütfen geçerli bir saat seçiniz.";
            return RedirectToAction(nameof(Create));
        }

        var appointmentDateTime = date.ToDateTime(parsedTime);
        var result = await _appointmentService.CreateAppointmentAsync(
            CurrentUserId, petId, serviceId, veterinarianId, appointmentDateTime);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Create));
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // Admin veya Veteriner: Onayla / Reddet / Tamamla
    [HttpPost]
    [Authorize(Roles = "Admin,Veteriner")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? examinationNotes)
    {
        var result = await _appointmentService.UpdateAppointmentStatusAsync(
            id, status, CurrentUserId, User.IsInRole("Admin"), examinationNotes);

        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index));
    }
}