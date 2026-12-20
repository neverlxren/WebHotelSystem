namespace WebHotelSystem.ViewModels;

public class BookingDetailsViewModel
{
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public DateTime BookingStart { get; set; }

    public DateTime BookingEnd { get; set; }

    public short AmountNights { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsLocked { get; set; }

    public int? GuestId { get; set; }

    public string? GuestName { get; set; }

    public string? GuestPhone { get; set; }

    public string? GuestEmail { get; set; }

    public short? GuestCount { get; set; }
}
