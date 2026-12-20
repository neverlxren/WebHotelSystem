using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebHotelSystem.Data;
using WebHotelSystem.Models;
using WebHotelSystem.ViewModels;

namespace WebHotelSystem.Controllers;

/// <summary>
/// Bookings: month "chessboard" (rooms x days), create/edit form, details popup, drag &amp; drop moves.
/// Dates are stored as midnight; a booking occupies the nights [BookingStart, BookingEnd).
/// </summary>
public class BookingController : Controller
{
    private const int MaxNights = 365; // amount_nights is smallint
    private readonly HotelDbContext _dbContext;

    public BookingController(HotelDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // ---------------------------------------------------------------- calendar

    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month)
    {
        var today = DateTime.Today;
        var monthStart = IsValidMonth(year, month)
            ? new DateTime(year!.Value, month!.Value, 1)
            : new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var apartments = await _dbContext.Apartments
            .AsNoTracking()
            .OrderBy(a => a.AppNumber)
            .Select(a => new BookingCalendarRowViewModel
            {
                AppNumber = a.AppNumber,
                Floor = a.Floor,
                Rooms = a.Rooms,
                IsReady = a.IsReady
            })
            .ToListAsync();

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.BookingStart < monthEnd && b.BookingEnd > monthStart)
            .Select(b => new
            {
                b.Id,
                b.AppNumb,
                GuestName = b.Guest != null ? b.Guest.ClientName : null,
                b.BookingStart,
                b.BookingEnd
            })
            .ToListAsync();

        var rowsByNumber = apartments.ToDictionary(r => r.AppNumber);
        foreach (var booking in bookings)
        {
            if (!rowsByNumber.TryGetValue(booking.AppNumb, out var row))
            {
                continue;
            }

            var start = booking.BookingStart.Date;
            var end = booking.BookingEnd.Date;
            row.Bookings.Add(new BookingBarViewModel
            {
                Id = booking.Id,
                AppNumb = booking.AppNumb,
                GuestName = booking.GuestName,
                BookingStart = start,
                BookingEnd = end,
                Nights = (end - start).Days,
                StartIndex = (start - monthStart).Days,
                EndIndex = (end - monthStart).Days,
                State = end <= today ? "past" : start <= today ? "current" : "future",
                IsLocked = end < today
            });
        }

        var weekAhead = today.AddDays(7);
        var model = new BookingCalendarViewModel
        {
            Year = monthStart.Year,
            Month = monthStart.Month,
            MonthStart = monthStart,
            DaysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month),
            Today = today,
            Rows = apartments,
            TotalBookings = bookings.Count,
            GuestsInHouse = await _dbContext.Bookings
                .CountAsync(b => b.GuestId != null && b.BookingStart <= today && b.BookingEnd > today),
            UpcomingArrivals = await _dbContext.Bookings
                .CountAsync(b => b.BookingStart > today && b.BookingStart <= weekAhead)
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BookingDetailsViewModel
            {
                Id = b.Id,
                AppNumb = b.AppNumb,
                BookingStart = b.BookingStart,
                BookingEnd = b.BookingEnd,
                AmountNights = b.AmountNights,
                CreatedAt = b.CreatedAt,
                UpdatedAt = b.UpdatedAt,
                GuestId = b.GuestId,
                GuestName = b.Guest != null ? b.Guest.ClientName : null,
                GuestPhone = b.Guest != null ? b.Guest.PhoneNumber : null,
                GuestEmail = b.Guest != null ? b.Guest.Email : null,
                GuestCount = b.Guest != null ? b.Guest.GuestCount : null
            })
            .FirstOrDefaultAsync();

        if (details == null)
        {
            return NotFound();
        }

        details.IsLocked = details.BookingEnd.Date < DateTime.Today;
        return PartialView("_BookingDetails", details);
    }

    // ---------------------------------------------------------------- create / edit

    [HttpGet]
    public async Task<IActionResult> Create(int? appNumb, DateTime? start)
    {
        var checkIn = (start ?? DateTime.Today).Date;
        var model = new BookingFormViewModel
        {
            AppNumb = appNumb ?? 0,
            BookingStart = checkIn,
            BookingEnd = checkIn.AddDays(1)
        };

        await PopulateOptionsAsync(model, currentAppNumb: null);
        return View("BookingForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            AddErrors(await ValidateAsync(null, model.AppNumb, model.GuestId,
                model.BookingStart!.Value.Date, model.BookingEnd!.Value.Date));
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model, currentAppNumb: null);
            return View("BookingForm", model);
        }

        var now = DateTime.Now;
        var booking = new Booking { CreatedAt = now };
        Apply(booking, model.AppNumb, model.GuestId, model.BookingStart!.Value.Date, model.BookingEnd!.Value.Date, now);

        _dbContext.Bookings.Add(booking);
        await _dbContext.SaveChangesAsync();

        return RedirectToMonth(booking.BookingStart);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var booking = await _dbContext.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
        {
            return NotFound();
        }

        var model = new BookingFormViewModel
        {
            Id = booking.Id,
            AppNumb = booking.AppNumb,
            GuestId = booking.GuestId,
            BookingStart = booking.BookingStart.Date,
            BookingEnd = booking.BookingEnd.Date,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt,
            IsLocked = booking.BookingEnd.Date < DateTime.Today
        };

        await PopulateOptionsAsync(model, booking.AppNumb);
        return View("BookingForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookingFormViewModel model)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            AddErrors(await ValidateAsync(booking, model.AppNumb, model.GuestId,
                model.BookingStart!.Value.Date, model.BookingEnd!.Value.Date));
        }

        if (!ModelState.IsValid)
        {
            model.Id = booking.Id;
            model.CreatedAt = booking.CreatedAt;
            model.UpdatedAt = booking.UpdatedAt;
            model.IsLocked = booking.BookingEnd.Date < DateTime.Today;
            await PopulateOptionsAsync(model, booking.AppNumb);
            return View("BookingForm", model);
        }

        Apply(booking, model.AppNumb, model.GuestId, model.BookingStart!.Value.Date, model.BookingEnd!.Value.Date, DateTime.Now);
        await _dbContext.SaveChangesAsync();

        return RedirectToMonth(booking.BookingStart);
    }

    // ---------------------------------------------------------------- drag & drop

    /// <summary>Called by the calendar script after a bar is moved or resized. Expects the anti-forgery token in the RequestVerificationToken header.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move([FromBody] BookingMoveRequest request)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id);
        if (booking == null)
        {
            return NotFound(new { message = "Бронь не найдена. Обновите страницу." });
        }

        var start = request.BookingStart.ToDateTime(TimeOnly.MinValue);
        var end = request.BookingEnd.ToDateTime(TimeOnly.MinValue);

        var errors = await ValidateAsync(booking, request.AppNumb, booking.GuestId, start, end);
        if (errors.Count > 0)
        {
            return BadRequest(new { message = string.Join(" ", errors.Select(e => e.Message)) });
        }

        Apply(booking, request.AppNumb, booking.GuestId, start, end, DateTime.Now);
        await _dbContext.SaveChangesAsync();

        return Ok(new { id = booking.Id, nights = booking.AmountNights });
    }

    // ---------------------------------------------------------------- delete

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
        {
            return NotFound();
        }

        var start = booking.BookingStart;
        _dbContext.Bookings.Remove(booking);
        await _dbContext.SaveChangesAsync();

        return RedirectToMonth(start);
    }

    // ---------------------------------------------------------------- rules

    /// <summary>
    /// Business rules shared by the form and drag &amp; drop.
    /// <paramref name="original"/> is null when creating a booking.
    /// </summary>
    private async Task<List<(string Field, string Message)>> ValidateAsync(
        Booking? original, int appNumb, int? guestId, DateTime start, DateTime end)
    {
        var errors = new List<(string Field, string Message)>();
        var today = DateTime.Today;

        if (original != null && original.BookingEnd.Date < today)
        {
            errors.Add((string.Empty, "Завершённую бронь изменить нельзя."));
            return errors;
        }

        if (end <= start)
        {
            errors.Add((nameof(BookingFormViewModel.BookingEnd), "Дата выезда должна быть позже даты заезда."));
        }
        else if ((end - start).Days > MaxNights)
        {
            errors.Add((nameof(BookingFormViewModel.BookingEnd), $"Бронь не может быть длиннее {MaxNights} ночей."));
        }

        // A stay that has already started keeps its check-in date; any other check-in must not be in the past.
        var keepsStartedCheckIn = original != null && original.BookingStart.Date == start;
        if (start < today && !keepsStartedCheckIn)
        {
            errors.Add((nameof(BookingFormViewModel.BookingStart), "Дата заезда не может быть в прошлом."));
        }

        if (end < today)
        {
            errors.Add((nameof(BookingFormViewModel.BookingEnd), "Дата выезда не может быть в прошлом."));
        }

        var apartment = await _dbContext.Apartments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AppNumber == appNumb);

        if (apartment == null)
        {
            errors.Add((nameof(BookingFormViewModel.AppNumb), "Номер не найден."));
        }
        else if (!apartment.IsReady && (original == null || original.AppNumb != appNumb))
        {
            errors.Add((nameof(BookingFormViewModel.AppNumb), $"Номер {appNumb} не готов к заселению."));
        }

        if (guestId.HasValue && !await _dbContext.Clients.AnyAsync(c => c.Id == guestId.Value))
        {
            errors.Add((nameof(BookingFormViewModel.GuestId), "Гость не найден."));
        }

        if (errors.Count == 0)
        {
            var ownId = original?.Id ?? 0;
            var conflict = await _dbContext.Bookings
                .AsNoTracking()
                .Where(b => b.AppNumb == appNumb && b.Id != ownId && b.BookingStart < end && start < b.BookingEnd)
                .OrderBy(b => b.BookingStart)
                .FirstOrDefaultAsync();

            if (conflict != null)
            {
                errors.Add((nameof(BookingFormViewModel.BookingStart),
                    $"Номер {appNumb} уже занят: бронь №{conflict.Id} " +
                    $"({conflict.BookingStart:dd.MM.yyyy} – {conflict.BookingEnd:dd.MM.yyyy})."));
            }
        }

        return errors;
    }

    private static void Apply(Booking booking, int appNumb, int? guestId, DateTime start, DateTime end, DateTime now)
    {
        booking.AppNumb = appNumb;
        booking.GuestId = guestId;
        booking.BookingStart = start;
        booking.BookingEnd = end;
        booking.AmountNights = (short)(end - start).Days;
        booking.UpdatedAt = now;
    }

    private void AddErrors(IEnumerable<(string Field, string Message)> errors)
    {
        foreach (var (field, message) in errors)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private async Task PopulateOptionsAsync(BookingFormViewModel model, int? currentAppNumb)
    {
        // Rooms that are not ready cannot receive new bookings; the booking's own room stays selectable.
        model.ApartmentOptions = await _dbContext.Apartments
            .AsNoTracking()
            .Where(a => a.IsReady || a.AppNumber == currentAppNumb)
            .OrderBy(a => a.AppNumber)
            .Select(a => new SelectListItem
            {
                Value = a.AppNumber.ToString(),
                Text = a.IsReady
                    ? "Номер " + a.AppNumber + " · этаж " + a.Floor
                    : "Номер " + a.AppNumber + " · не готов"
            })
            .ToListAsync();

        model.GuestOptions = await _dbContext.Clients
            .AsNoTracking()
            .OrderBy(c => c.ClientName)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.ClientName + " · " + c.PhoneNumber
            })
            .ToListAsync();
    }

    private RedirectToActionResult RedirectToMonth(DateTime date)
    {
        return RedirectToAction(nameof(Index), new { year = date.Year, month = date.Month });
    }

    private static bool IsValidMonth(int? year, int? month)
    {
        return year is >= 2000 and <= 2100 && month is >= 1 and <= 12;
    }
}
