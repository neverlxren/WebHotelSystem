namespace WebHotelSystem.ViewModels;

/// <summary>Month "chessboard": rows are apartments, columns are the days (nights) of the month.</summary>
public class BookingCalendarViewModel
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateTime MonthStart { get; set; }

    public int DaysInMonth { get; set; }

    public DateTime Today { get; set; }

    public List<BookingCalendarRowViewModel> Rows { get; set; } = [];

    public int TotalBookings { get; set; }

    public int GuestsInHouse { get; set; }

    public int UpcomingArrivals { get; set; }

    public DateTime PreviousMonth => MonthStart.AddMonths(-1);

    public DateTime NextMonth => MonthStart.AddMonths(1);
}

public class BookingCalendarRowViewModel
{
    public int AppNumber { get; set; }

    public int Floor { get; set; }

    public short Rooms { get; set; }

    public bool IsReady { get; set; }

    public List<BookingBarViewModel> Bookings { get; set; } = [];
}

/// <summary>One booking bar. Day indexes are counted from the first day of the shown month and may fall outside it.</summary>
public class BookingBarViewModel
{
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public string? GuestName { get; set; }

    public DateTime BookingStart { get; set; }

    public DateTime BookingEnd { get; set; }

    public int Nights { get; set; }

    public int StartIndex { get; set; }

    public int EndIndex { get; set; }

    /// <summary>future, current or past.</summary>
    public string State { get; set; } = "future";

    /// <summary>Checkout is already in the past: the booking can no longer be changed.</summary>
    public bool IsLocked { get; set; }
}
