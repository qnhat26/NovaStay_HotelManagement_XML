using System.ComponentModel.DataAnnotations;

namespace NovaStay.Models;

public class BookingForm
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn khách hàng")]
    public int CustomerId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn phòng")]
    public int RoomId { get; set; }
    [DataType(DataType.Date)]
    public DateTime Arrival { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    public DateTime Departure { get; set; } = DateTime.Today.AddDays(1);

    [Range(1, 30)]
    public int Guests { get; set; } = 1;

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class LoginForm
{
    [Required]
    public string UserName { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class StaffForm
{
    [Required, MaxLength(50)]
    public string UserName { get; set; } = "";

    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = "";

    [Required]
    public string Role { get; set; } = "Reception";
}

public class PasswordForm
{
    [Required, DataType(DataType.Password)]
    public string Current { get; set; } = "";

    [Required, DataType(DataType.Password), MinLength(8)]
    public string NewPassword { get; set; } = "";
}

public static class Labels
{
    public static string Status(BookingStatus v) => v switch
    {
        BookingStatus.Reserved => "Đã đặt",
        BookingStatus.CheckedIn => "Đang lưu trú",
        BookingStatus.CheckedOut => "Đã trả phòng",
        _ => "Đã hủy"
    };

    public static string Condition(RoomCondition v) => v switch
    {
        RoomCondition.Ready => "Sẵn sàng",
        RoomCondition.Cleaning => "Chờ dọn",
        _ => "Bảo trì"
    };

    public static string Money(decimal v) => v.ToString("N0",
        System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " ₫";

    public static string Method(PaymentMethod? v) => v switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.Transfer => "Chuyển khoản",
        PaymentMethod.Card => "Thẻ",
        _ => "—"
    };
}
