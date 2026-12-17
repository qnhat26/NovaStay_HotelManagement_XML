using NovaStay.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Data;

public static class DemoSeed
{
    public static async Task RunAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<HotelDbContext>();
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[]
        {
            "Admin",
            "Reception"
        }) if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new IdentityRole(role)));
        foreach (var (name, full, role, pass) in new[]
        {
            ("admin", "Quản trị viên", "Admin", "Admin@12345"),
            ("letan", "Nhân viên lễ tân", "Reception", "Letan@12345")
        })
        {
            var user = await users.FindByNameAsync(name);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = name,
                    FullName = full
                };
                Check(await users.CreateAsync(user, pass));
                Check(await users.AddToRoleAsync(user, role));
            }
        }
        if (!await db.RoomTypes.AnyAsync())
        {
            var std = new RoomType
            {
                Code = "STD",
                Name = "Standard",
                Capacity = 2
            };
            var dlx = new RoomType
            {
                Code = "DLX",
                Name = "Deluxe",
                Capacity = 3
            };
            var suite = new RoomType
            {
                Code = "STE",
                Name = "Suite",
                Capacity = 4
            };
            db.RoomTypes.AddRange(std, dlx, suite);
            db.Rooms.AddRange(new Room
            {
                Code = "P101",
                Name = "Phòng 101",
                Floor = 1,
                RoomType = std,
                NightlyRate = 550000
            }, new Room
            {
                Code = "P102",
                Name = "Phòng 102",
                Floor = 1,
                RoomType = std,
                NightlyRate = 550000
            }, new Room
            {
                Code = "P201",
                Name = "Phòng 201",
                Floor = 2,
                RoomType = dlx,
                NightlyRate = 900000
            }, new Room
            {
                Code = "P202",
                Name = "Phòng 202",
                Floor = 2,
                RoomType = dlx,
                NightlyRate = 900000,
                Condition = RoomCondition.Maintenance
            }, new Room
            {
                Code = "P301",
                Name = "Phòng 301",
                Floor = 3,
                RoomType = suite,
                NightlyRate = 1500000
            }, new Room
            {
                Code = "P302",
                Name = "Phòng 302",
                Floor = 3,
                RoomType = suite,
                NightlyRate = 1500000
            }, new Room
            {
                Code = "P303",
                Name = "Phòng 303",
                Floor = 3,
                RoomType = suite,
                NightlyRate = 1200000
            });
            db.Customers.AddRange(new Customer
            {
                Code = "KH001",
                FullName = "Khách mẫu An",
                Phone = "0900000001"
            }, new Customer
            {
                Code = "KH002",
                FullName = "Khách mẫu Bình",
                Phone = "0900000002"
            });
            db.HotelServices.AddRange(new HotelService
            {
                Code = "DV01",
                Name = "Ăn sáng",
                Price = 100000,
                Unit = "Suất"
            }, new HotelService
            {
                Code = "DV02",
                Name = "Giặt ủi",
                Price = 150000,
                Unit = "Lần"
            }, new HotelService
            {
                Code = "DV03",
                Name = "Đưa đón sân bay",
                Price = 300000,
                Unit = "Chuyến"
            }, new HotelService
            {
                Code = "DV04",
                Name = "Minibar",
                Price = 120000,
                Unit = "Phần"
            }, new HotelService
            {
                Code = "DV05",
                Name = "Spa",
                Price = 500000,
                Unit = "Lần"
            });
            await db.SaveChangesAsync();
        }
    }

    static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
