using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NovaStay.Models;

public class AppUser : IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";
}

public enum RoomCondition
{
    Ready, Cleaning, Maintenance
}

public enum BookingStatus
{
    Reserved, CheckedIn, CheckedOut, Cancelled
}

public enum PaymentMethod
{
    Cash, Transfer, Card
}

public class Customer
{
    public int Id { get; set; }
    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";

    [MaxLength(20), Phone]
    public string? Phone { get; set; }
    [MaxLength(100), EmailAddress]
    public string? Email { get; set; }
    [MaxLength(20)]
    public string? IdentityNumber { get; set; }
    [MaxLength(200)]
    public string? Address { get; set; }
}

public class RoomType
{
    public int Id { get; set; }
    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Range(1, 30)]
    public int Capacity { get; set; } = 2;

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class Room
{
    public int Id { get; set; }
    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    [Range(typeof(decimal), "1", "100000000")]
    public decimal NightlyRate { get; set; }
    [Range(0, 100)]
    public int Floor { get; set; }
    public RoomCondition Condition { get; set; } = RoomCondition.Ready;
}

public class HotelService
{
    public int Id { get; set; }
    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Range(typeof(decimal), "0", "100000000")]
    public decimal Price { get; set; }
    [Required, MaxLength(50)]
    public string Unit { get; set; } = "";

    public bool IsActive { get; set; } = true;
}

public class Booking
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public DateTime Arrival { get; set; }
    public DateTime Departure { get; set; }
    public int Guests { get; set; }
    public decimal NightlyRate { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Reserved;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? CheckedInAt { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    [MaxLength(500)]
    public string? Notes { get; set; }
    public List<ServiceUsage> Usages { get; set; } = new();

    public Invoice? Invoice { get; set; }
    [NotMapped]
    public int Nights => Math.Max(1, (Departure.Date - Arrival.Date).Days);

    [NotMapped]
    public decimal RoomTotal => Nights * NightlyRate;

    [NotMapped]
    public decimal ServiceTotal => Usages.Sum(x => x.Amount);

    [NotMapped]
    public decimal Total => RoomTotal + ServiceTotal;

    [NotMapped]
    public string Code => $"DP{Id:D5}";
}

public class ServiceUsage
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public int HotelServiceId { get; set; }
    public HotelService HotelService { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime UsedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public decimal Amount => Quantity * UnitPrice;
}

public class Invoice
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public decimal RoomAmount { get; set; }
    public decimal ServiceAmount { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.Now;

    public DateTime? PaidAt { get; set; }
    public PaymentMethod? Method { get; set; }
    [NotMapped]
    public decimal Total => RoomAmount + ServiceAmount;

    [NotMapped]
    public string Code => $"HD{Id:D5}";
}
