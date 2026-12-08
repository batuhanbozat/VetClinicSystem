using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        // 1. Roller
        string[] roles = { "Admin", "Veteriner", "Uye" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Admin Kullanıcısı (Ödev gereği: b241210015@sakarya.edu.tr / sau)
        var adminEmail = "b241210015@sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Batuhan Bozat (Admin)",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, "sau");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        // 3. Örnek Klinik, Hizmet ve Veteriner (Test kolaylığı için)
        if (!await context.Clinics.AnyAsync())
        {
            var clinic = new Clinic
            {
                Name = "Sakarya Pati Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 555 00 00",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0)
            };
            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();

            var services = new List<Service>
            {
                new() { Name = "Genel Muayene", Description = "Detaylı fiziksel muayene", DurationMinutes = 30, Price = 500, ClinicId = clinic.Id },
                new() { Name = "Karma Aşı", Description = "Yıllık koruyucu karma aşı uygulaması", DurationMinutes = 20, Price = 750, ClinicId = clinic.Id },
                new() { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1200, ClinicId = clinic.Id }
            };
            context.Services.AddRange(services);
            await context.SaveChangesAsync();

            // Örnek Veteriner Hesabı
            var vetEmail = "vet@vetclinic.com";
            var vetUser = await userManager.FindByEmailAsync(vetEmail);
            if (vetUser == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    FullName = "Dr. Ahmet Yılmaz",
                    EmailConfirmed = true
                };
                var vetResult = await userManager.CreateAsync(vetUser, "sau");
                if (vetResult.Succeeded)
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }

            var vet = new Veterinarian
            {
                FullName = "Dr. Ahmet Yılmaz",
                Specialties = "Küçük Hayvan, Dahiliye",
                ClinicId = clinic.Id,
                UserId = vetUser.Id,
                Services = services
            };
            context.Veterinarians.Add(vet);
            await context.SaveChangesAsync();

            // Örnek Müsaitlik (Hafta içi 09:00 - 17:00)
            var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            foreach (var day in weekdays)
            {
                context.VetAvailabilities.Add(new VetAvailability
                {
                    VeterinarianId = vet.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                });
            }
            await context.SaveChangesAsync();
        }
    }
}