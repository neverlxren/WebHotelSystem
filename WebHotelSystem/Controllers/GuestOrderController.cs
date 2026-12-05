using Microsoft.AspNetCore.Mvc;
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
    public IActionResult Create()
    {
        return View("NewOrder", new NewGuestOrderViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(NewGuestOrderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("NewOrder", model);
        }

        // чек существует ли квартира
        var apartmentExists = await _dbContext.Apartments
            .AnyAsync(a => a.AppNumber == model.AppNumb);

        if (!apartmentExists)
        {
            ModelState.AddModelError(nameof(model.AppNumb), "Квартира с таким номером не найдена");
            return View("NewOrder", model);
        }

        // ищем существующего гостя по нейму
        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.ClientName == model.ClientName);

        // Если гостя нет — создаём нового
        if (client is null)
        {
            client = new Client
            {
                ClientName = model.ClientName,
                PhoneNumber = "", // TODO: заглушка, т.к. формы заявки не спрашивает телефон
                Email = "", // TODO: заглушка, т.к. форма заявки не спрашивает email
                RegStatus = "registred",
                GuestCount = 1,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _dbContext.Clients.Add(client);
            await _dbContext.SaveChangesAsync(); // сохраняем, чтобы получить client.Id
        }

        var order = new GuestOrder
        {
            AppNumb = model.AppNumb,
            Guest = client.Id,
            OrderStatus = "new",
            Description = model.Description,
            RealisedBy = "", // исполнитель ещё не назначен; колонка в БД NOT NULL
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        _dbContext.GuestOrders.Add(order);
        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(GuestOrders));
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

