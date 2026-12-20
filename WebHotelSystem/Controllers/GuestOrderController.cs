using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebHotelSystem.Data;
using WebHotelSystem.Models;
using WebHotelSystem.ViewModels;

namespace WebHotelSystem.Controllers;

public class GuestOrderController : Controller
{
    private readonly HotelDbContext _dbContext;

    public GuestOrderController(HotelDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GuestOrders()
    {
        var orders = await _dbContext.GuestOrders
            .Include(order => order.GuestNavigation)
            .Include(order => order.AppNumbNavigation)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new NewGuestOrderViewModel();
        await PopulateCreateOptionsAsync(model);
        return View("NewOrder", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewGuestOrderViewModel model)
    {
        model.Description = model.Description?.Trim() ?? string.Empty;

        if (ModelState.IsValid && !await _dbContext.Clients.AnyAsync(c => c.Id == model.ClientId))
        {
            ModelState.AddModelError(nameof(model.ClientId), "Выбранный гость не найден.");
        }

        if (ModelState.IsValid && !await _dbContext.Apartments.AnyAsync(a => a.AppNumber == model.AppNumb))
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Выбранный номер не найден.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateOptionsAsync(model);
            return View("NewOrder", model);
        }

        var now = DateTime.Now;
        var order = new GuestOrder
        {
            AppNumb = model.AppNumb,
            Guest = model.ClientId,
            OrderStatus = "New",
            Description = model.Description,
            RealisedBy = "", // исполнитель ещё не назначен
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.GuestOrders.Add(order);
        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(GuestOrders));
    }

    private async Task PopulateCreateOptionsAsync(NewGuestOrderViewModel model)
    {
        model.ClientOptions = await _dbContext.Clients
            .AsNoTracking()
            .OrderBy(c => c.ClientName)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.ClientName + " · " + c.PhoneNumber
            })
            .ToListAsync();

        model.ApartmentOptions = await _dbContext.Apartments
            .AsNoTracking()
            .OrderBy(a => a.AppNumber)
            .Select(a => new SelectListItem
            {
                Value = a.AppNumber.ToString(),
                Text = "Номер " + a.AppNumber
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> GuestOrderDetails(int? id)
    {
        var order = await _dbContext.GuestOrders
            .Include(o => o.GuestNavigation)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(ToEditViewModel(order));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateGuestOrder(GuestOrderEditViewModel model)
    {
        var order = await _dbContext.GuestOrders
            .Include(o => o.GuestNavigation)
            .FirstOrDefaultAsync(o => o.Id == model.Id);

        if (order == null)
        {
            return NotFound();
        }

        var normalizedStatus = NormalizeOrderStatus(model.OrderStatus);
        var isValidStatus = normalizedStatus is "New" or "InProgress" or "Completed" or "Cancelled";

        if (!isValidStatus)
        {
            ModelState.AddModelError(nameof(model.OrderStatus), "Выберите допустимый статус заявки.");
        }

        if (!ModelState.IsValid)
        {
            var viewModel = ToEditViewModel(order);
            viewModel.RealisedBy = model.RealisedBy;

            if (!isValidStatus)
            {
                ModelState.Remove(nameof(model.OrderStatus));
                ModelState.AddModelError(nameof(model.OrderStatus), "Выберите допустимый статус заявки.");
            }

            return View(nameof(GuestOrderDetails), viewModel);
        }

        order.OrderStatus = normalizedStatus;
        order.RealisedBy = model.RealisedBy?.Trim() ?? string.Empty;
        order.UpdatedAt = DateTime.Now;

        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(GuestOrderDetails), new { id = order.Id });
    }

    private static GuestOrderEditViewModel ToEditViewModel(GuestOrder order)
    {
        return new GuestOrderEditViewModel
        {
            Id = order.Id,
            AppNumb = order.AppNumb,
            GuestName = order.GuestNavigation?.ClientName ?? "Не указан",
            CreatedAt = order.CreatedAt,
            Description = order.Description,
            OrderStatus = NormalizeOrderStatus(order.OrderStatus),
            RealisedBy = order.RealisedBy,
            UpdatedAt = order.UpdatedAt
        };
    }

    private static string NormalizeOrderStatus(string? status)
    {
        return status?.Trim().ToLowerInvariant() switch
        {
            "new" => "New",
            "inprogress" => "InProgress",
            "completed" => "Completed",
            "cancelled" => "Cancelled",
            _ => status?.Trim() ?? string.Empty
        };
    }
}

