using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WebHotelSystem.ViewModels;

public class BookingFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите номер.")]
    public int AppNumb { get; set; }

    /// <summary>Empty means a booking without a guest (room block).</summary>
    public int? GuestId { get; set; }

    [Required(ErrorMessage = "Укажите дату заезда.")]
    [DataType(DataType.Date)]
    public DateTime? BookingStart { get; set; }

    [Required(ErrorMessage = "Укажите дату выезда.")]
    [DataType(DataType.Date)]
    public DateTime? BookingEnd { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool IsLocked { get; set; }

    public List<SelectListItem> ApartmentOptions { get; set; } = [];

    public List<SelectListItem> GuestOptions { get; set; } = [];
}
