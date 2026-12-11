using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;

    public PetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdminOrVet => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        var query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsQueryable();

        // Üye sadece kendi hayvanlarını görür
        if (!IsAdminOrVet)
            query = query.Where(p => p.OwnerId == CurrentUserId);

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations.OrderByDescending(v => v.DateAdministered))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null) return NotFound();

        // IDOR Koruması
        if (!IsAdminOrVet && pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(pet);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet)
    {
        pet.OwnerId = CurrentUserId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (!ModelState.IsValid) return View(pet);

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{pet.Name} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet == null) return NotFound();

        if (!IsAdminOrVet && pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet pet)
    {
        if (id != pet.Id) return BadRequest();

        var existing = await _context.Pets.FindAsync(id);
        if (existing == null) return NotFound();

        if (!IsAdminOrVet && existing.OwnerId != CurrentUserId)
            return Forbid();

        ModelState.Remove(nameof(Pet.OwnerId));
        if (!ModelState.IsValid) return View(pet);

        existing.Name = pet.Name;
        existing.Species = pet.Species;
        existing.Breed = pet.Breed;
        existing.BirthDate = pet.BirthDate;
        existing.WeightKg = pet.WeightKg;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{existing.Name} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet == null) return NotFound();

        if (!IsAdminOrVet && pet.OwnerId != CurrentUserId)
            return Forbid();

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{pet.Name} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // --- Aşı Kaydı Ekleme & Silme ---

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVaccination(VaccinationRecord record)
    {
        var pet = await _context.Pets.FindAsync(record.PetId);
        if (pet == null) return NotFound();

        if (!IsAdminOrVet && pet.OwnerId != CurrentUserId)
            return Forbid();

        if (ModelState.IsValid)
        {
            _context.VaccinationRecords.Add(record);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Aşı kaydı eklendi.";
        }
        else
        {
            TempData["Error"] = "Aşı bilgilerini kontrol ediniz.";
        }

        return RedirectToAction(nameof(Details), new { id = record.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVaccination(int id)
    {
        var record = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null) return NotFound();

        if (!IsAdminOrVet && record.Pet?.OwnerId != CurrentUserId)
            return Forbid();

        var petId = record.PetId;
        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Details), new { id = petId });
    }
}