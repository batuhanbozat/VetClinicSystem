using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var services = await _context.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service service)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", service.ClinicId);
            return View(service);
        }

        _context.Services.Add(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", service.ClinicId);
        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service service)
    {
        if (id != service.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", service.ClinicId);
            return View(service);
        }

        _context.Update(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        try
        {
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Hizmet silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Bu hizmete bağlı randevular olduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index));
    }
}