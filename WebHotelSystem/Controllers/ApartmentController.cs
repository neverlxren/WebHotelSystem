using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebHotelSystem.Data;
using WebHotelSystem.Models;
using WebHotelSystem.ViewModels;

namespace WebHotelSystem.Controllers;

public class ApartmentController : Controller
{

    private readonly HotelDbContext _dbContext;

    public ApartmentController(HotelDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET
    [HttpGet]
    public async Task<IActionResult> ApartmentList()
    {
        var apartments = await _dbContext.Apartments
            .ToListAsync();

        return View(apartments);
    }


    [HttpGet]
    public async Task<IActionResult> ApartmentDetails(int id)
    {
        var apartment = await _dbContext.Apartments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (apartment == null)
        {
            return NotFound();
        }

        return View(new ApartmentEditViewModel
        {
            Id = apartment.Id,
            AppNumber = apartment.AppNumber,
            IsReady = apartment.IsReady
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditApartment(ApartmentEditViewModel model)
    {
        var apartment = await _dbContext.Apartments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == model.Id);

        if (apartment == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(ApartmentDetails), model);
        }

        if (await _dbContext.Apartments.AnyAsync(a => 
                a.AppNumber == model.AppNumber && a.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.AppNumber), "Номер комнаты уже используется.");
            return View(nameof(ApartmentDetails), model); // проверка на уникальность 
        }

        if (apartment.AppNumber != model.AppNumber &&
            (await _dbContext.Bookings.AnyAsync(b => b.AppNumb == apartment.AppNumber) ||
             await _dbContext.Cleanings.AnyAsync(c => c.AppNumb == apartment.AppNumber) ||
             await _dbContext.GuestOrders.AnyAsync(o => o.AppNumb == apartment.AppNumber) ||
             await _dbContext.HotelWifiSettings.AnyAsync(s => s.AppNumb == apartment.AppNumber)))
        {
            ModelState.AddModelError(nameof(model.AppNumber),
                "Нельзя изменить номер комнаты, пока с ним связаны бронирования или другие записи.");
            return View(nameof(ApartmentDetails), model);
        }

        var updatedAt = DateTime.Now;
        var updatedRows = await _dbContext.Apartments
            .Where(a => a.Id == model.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.AppNumber, model.AppNumber) 
                .SetProperty(a => a.IsReady, model.IsReady)
                .SetProperty(a => a.UpdatedAt, updatedAt));

        if (updatedRows == 0)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(ApartmentDetails), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ApartmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(ApartmentCreate), model);
        }

        if (await _dbContext.Apartments.AnyAsync(a => a.AppNumber == model.AppNumber))
        {
            ModelState.AddModelError(nameof(model.AppNumber), "Apartment with this number already exists");
            return View(nameof(ApartmentCreate), model);
        }

        var apartment = new Apartment
        {
            AppNumber = model.AppNumber,
            Rooms = model.Rooms,
            Floor = model.Floor,
            IsFront = model.IsFront,
            PricePerNight = model.PricePerNight,
            IsReady = true, // новая квартира сразу готова к заселению
            UpdatedAt = DateTime.Now
        };

        _dbContext.Apartments.Add(apartment);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(ApartmentList));
    }

    [HttpGet]
    public async Task<IActionResult> ApartmentCreate()
    {
        return View();
    }

}


// bookings: view all, create booking, update booking, details booking ... etc.

// ? client + booking: