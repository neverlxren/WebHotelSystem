using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WebHotelSystem.ViewModels;

public class CleaningFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите существующий номер апартамента.")]
    public int AppNumb { get; set; }

    [Required(ErrorMessage = "Укажите статус уборки.")]
    [StringLength(32, ErrorMessage = "Статус не должен превышать 32 символа.")]
    public string CleaningStatus { get; set; } = "in process";

    [StringLength(32, ErrorMessage = "Имя исполнителя не должно превышать 32 символа.")]
    public string? RealisedBy { get; set; }

    public List<SelectListItem> AvailableApartments { get; set; } = [];
}