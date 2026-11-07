using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence;

public static class DevelopmentSeeder
{
    public static async Task SeedAsync(
        BboneDbContext db,
        IPasswordService passwords,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        Guard.Against(password.Length < 16, "WEAK_DEMO_PASSWORD", "Mật khẩu demo phải từ 16 ký tự.");
        if (await db.Clinics.AnyAsync(cancellationToken))
        {
            return;
        }

        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        var clinic = new Clinic
        {
            Name = "BBONE Demo Clinic",
            Address = "Cơ sở mô phỏng dùng kiểm thử nội bộ",
            Phone = "0900000000",
            Latitude = 10.7769,
            Longitude = 106.7009
        };
        db.Clinics.Add(clinic);
        var service = new ClinicService
        {
            ClinicId = clinic.Id,
            Name = "Dịch vụ khám mô phỏng",
            Price = 300000,
            DurationMinutes = 30
        };
        db.ClinicServices.Add(service);
        User? doctor = null;
        foreach (var role in new[]
            {
                Roles.Doctor,
                Roles.Receptionist,
                Roles.ClinicManager,
                Roles.Commerce,
                Roles.Finance,
                Roles.Editor,
                Roles.Reviewer,
                Roles.Customer
            }

        )
        {
            var user = new User
            {
                Email = role.ToLowerInvariant() + "@bbone.example",
                Name = "Demo " + role,
                Phone = "0900000000",
                Role = role,
                Verified = true
            };
            user.PasswordHash = passwords.Hash(user, password);
            db.Users.Add(user);
            if (role is Roles.Doctor or Roles.Receptionist or Roles.ClinicManager)
            {
                db.ClinicGrants.Add(new ClinicGrant
                    {
                        UserId = user.Id,
                        ClinicId = clinic.Id
                    });
            }

            if (role == Roles.Doctor)
            {
                doctor = user;
            }
        }

        for (var day = 1; day <= 7; day++)
        for (var hour = 2; hour < 9; hour++)
        db.Slots.Add(new Slot
            {
                ClinicId = clinic.Id,
                ServiceId = service.Id,
                DoctorId = doctor!.Id,
                StartsAt = DateTime.UtcNow.Date.AddDays(day).AddHours(hour),
                EndsAt = DateTime.UtcNow.Date.AddDays(day).AddHours(hour).AddMinutes(30),
                Capacity = 1
            });
        foreach (var (sku, name, price) in new[]
            {
                ("DEMO-JOINT", "BBONE Joint Plus Demo", 490000L),
                ("DEMO-CALCIUM", "BBONE Calcium D3 Demo", 380000L),
                ("DEMO-COLLAGEN", "BBONE Collagen II Demo", 550000L)
            }

        )
        db.Products.Add(new Product
            {
                Sku = sku,
                Name = name,
                Price = price,
                Category = "Demo",
                Brand = "BBONE",
                OnHand = 100,
                Published = true,
                Description = "Dữ liệu mô phỏng để kiểm thử phần mềm, không phải thông tin công dụng hoặc sản phẩm thật."
            });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}
