using NovaStay.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Data;

public class HotelDbContext(DbContextOptions<HotelDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<RoomType> RoomTypes => Set<RoomType>();

    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<HotelService> HotelServices => Set<HotelService>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<ServiceUsage> ServiceUsages => Set<ServiceUsage>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Customer>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Customer>().HasIndex(x => x.IdentityNumber).IsUnique().HasFilter("[IdentityNumber] IS NOT NULL");
        b.Entity<RoomType>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Room>().HasIndex(x => x.Code).IsUnique();
        b.Entity<HotelService>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Booking>().HasIndex(x => new
        {
            x.RoomId,
            x.Status,
            x.Arrival,
            x.Departure
        });
        b.Entity<Invoice>().HasIndex(x => x.BookingId).IsUnique();
        b.Entity<Booking>().HasOne(x => x.Invoice).WithOne(x => x.Booking).HasForeignKey<Invoice>(x => x.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        foreach (var fk in b.Model.GetEntityTypes().Where(t => t.ClrType.Namespace == typeof(Booking).Namespace
            && t.ClrType != typeof(AppUser)).SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        foreach (var p in b.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Where(p =>
            p.ClrType == typeof(decimal)))
        {
            p.SetPrecision(18);
            p.SetScale(2);
        }
        b.Entity<Booking>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Booking_Dates", "[Departure]>[Arrival]");
            t.HasCheckConstraint("CK_Booking_Guests", "[Guests]>0");
            t.HasCheckConstraint("CK_Booking_Rate", "[NightlyRate]>0");
        });
        b.Entity<Room>().ToTable(t => t.HasCheckConstraint("CK_Room_Rate", "[NightlyRate]>0"));
        b.Entity<RoomType>().ToTable(t => t.HasCheckConstraint("CK_Type_Capacity", "[Capacity]>0"));
        b.Entity<HotelService>().ToTable(t => t.HasCheckConstraint("CK_Service_Price", "[Price]>=0"));
        b.Entity<ServiceUsage>().ToTable(t => t.HasCheckConstraint("CK_Usage", "[Quantity]>0 AND [UnitPrice]>=0"));
        b.Entity<Invoice>().ToTable(t => t.HasCheckConstraint("CK_Invoice",
            "[RoomAmount]>=0 AND [ServiceAmount]>=0 AND (([PaidAt] IS NULL AND [Method] IS NULL) OR ([PaidAt] IS NOT NULL AND [Method] IS NOT NULL))"));
    }
}
