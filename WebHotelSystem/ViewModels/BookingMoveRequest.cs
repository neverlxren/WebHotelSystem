namespace WebHotelSystem.ViewModels;

/// <summary>JSON body sent by the calendar after a booking bar is dragged or resized.</summary>
public class BookingMoveRequest
{
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public DateOnly BookingStart { get; set; }

    public DateOnly BookingEnd { get; set; }
}
