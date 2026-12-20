using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebHotelSystem.Data;
using WebHotelSystem.Models;
using WebHotelSystem.ViewModels;

namespace WebHotelSystem.Controllers;

public class CleaningController : Controller
{
    private const string CleaningRoomUniqueConstraint = "cleaning_app_numb_key";
    private readonly HotelDbContext _dbContext;

    public CleaningController(HotelDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cleanings = await _dbContext.Cleanings
            .AsNoTracking()
            .OrderBy(cleaning => cleaning.AppNumb)
            .Select(cleaning => new CleaningListItemViewModel
            {
                Id = cleaning.Id,
                AppNumb = cleaning.AppNumb,
                CleaningStatus = cleaning.CleaningStatus,
                RealisedBy = cleaning.RealisedBy,
                UpdatedAt = cleaning.UpdatedAt
            })
            .ToListAsync();

        return View("CleaningList", cleanings);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var cleaning = await _dbContext.Cleanings
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new CleaningDetailsViewModel
            {
                Id = item.Id,
                AppNumb = item.AppNumb,
                CleaningStatus = item.CleaningStatus,
                CreatedAt = item.CreatedAt,
                RealisedBy = item.RealisedBy,
                UpdatedAt = item.UpdatedAt
            })
            .FirstOrDefaultAsync();

        return cleaning == null ? NotFound() : View("CleaningDetails", cleaning);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CleaningFormViewModel();
        await PopulateAvailableApartmentsAsync(model);
        return View("CleaningCreate", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CleaningFormViewModel model)
    {
        NormalizeForm(model);

        if (ModelState.IsValid && !await _dbContext.Apartments.AnyAsync(apartment =>
                apartment.AppNumber == model.AppNumb))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Выбранный номер апартамента не существует.");
        }

        if (ModelState.IsValid && await _dbContext.Cleanings.AnyAsync(cleaning =>
                cleaning.AppNumb == model.AppNumb))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Для этого апартамента уже создана запись уборки.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateAvailableApartmentsAsync(model);
            return View("CleaningCreate", model);
        }

        var now = DateTime.Now;
        var cleaning = new Cleaning
        {
            AppNumb = model.AppNumb,
            CleaningStatus = model.CleaningStatus,
            RealisedBy = model.RealisedBy,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Cleanings.Add(cleaning);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsCleaningRoomUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Для этого апартамента уже создана запись уборки.");
            await PopulateAvailableApartmentsAsync(model);
            return View("CleaningCreate", model);
        }

        return RedirectToAction(nameof(Details), new { id = cleaning.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var cleaning = await _dbContext.Cleanings
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (cleaning == null)
        {
            return NotFound();
        }

        var model = new CleaningFormViewModel
        {
            Id = cleaning.Id,
            AppNumb = cleaning.AppNumb,
            CleaningStatus = cleaning.CleaningStatus,
            RealisedBy = cleaning.RealisedBy
        };

        await PopulateAvailableApartmentsAsync(model, cleaning.Id);
        return View("CleaningEdit", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CleaningFormViewModel model)
    {
        var cleaning = await _dbContext.Cleanings.FirstOrDefaultAsync(item => item.Id == id);

        if (cleaning == null)
        {
            return NotFound();
        }

        NormalizeForm(model);

        if (ModelState.IsValid && !await _dbContext.Apartments.AnyAsync(apartment =>
                apartment.AppNumber == model.AppNumb))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Выбранный номер апартамента не существует.");
        }

        if (ModelState.IsValid && await _dbContext.Cleanings.AnyAsync(item =>
                item.AppNumb == model.AppNumb && item.Id != cleaning.Id))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Для этого апартамента уже создана запись уборки.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = cleaning.Id;
            await PopulateAvailableApartmentsAsync(model, cleaning.Id);
            return View("CleaningEdit", model);
        }

        cleaning.AppNumb = model.AppNumb;
        cleaning.CleaningStatus = model.CleaningStatus;
        cleaning.RealisedBy = model.RealisedBy;
        cleaning.UpdatedAt = DateTime.Now;

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsCleaningRoomUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Для этого апартамента уже создана запись уборки.");
            model.Id = cleaning.Id;
            await PopulateAvailableApartmentsAsync(model, cleaning.Id);
            return View("CleaningEdit", model);
        }

        return RedirectToAction(nameof(Details), new { id = cleaning.Id });
    }

    private async Task PopulateAvailableApartmentsAsync(CleaningFormViewModel model, int? currentCleaningId = null)
    {
        var apartments = _dbContext.Apartments.AsNoTracking();

        if (currentCleaningId.HasValue)
        {
            apartments = apartments.Where(apartment => !_dbContext.Cleanings.Any(cleaning =>
                cleaning.AppNumb == apartment.AppNumber && cleaning.Id != currentCleaningId.Value));
        }
        else
        {
            apartments = apartments.Where(apartment => !_dbContext.Cleanings.Any(cleaning =>
                cleaning.AppNumb == apartment.AppNumber));
        }

        model.AvailableApartments = await apartments
            .OrderBy(apartment => apartment.AppNumber)
            .Select(apartment => new SelectListItem
            {
                Value = apartment.AppNumber.ToString(),
                Text = $"Апартамент {apartment.AppNumber} · этаж {apartment.Floor}"
            })
            .ToListAsync();
    }

    private static void NormalizeForm(CleaningFormViewModel model)
    {
        model.CleaningStatus = model.CleaningStatus?.Trim() ?? string.Empty;
        model.RealisedBy = string.IsNullOrWhiteSpace(model.RealisedBy) ? null : model.RealisedBy.Trim();
    }

    private static bool IsCleaningRoomUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException &&
               postgresException.SqlState == "23505" &&
               postgresException.ConstraintName == CleaningRoomUniqueConstraint;
    }
}