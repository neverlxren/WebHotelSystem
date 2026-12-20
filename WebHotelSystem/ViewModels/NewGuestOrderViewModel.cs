using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WebHotelSystem.ViewModels;

public class NewGuestOrderViewModel
{
   [Range(1, int.MaxValue, ErrorMessage = "Выберите гостя из списка.")]
   public int ClientId { get; set; }

   [Range(1, int.MaxValue, ErrorMessage = "Выберите номер из списка.")]
   public int AppNumb { get; set; }

   [Required(ErrorMessage = "Опишите запрос гостя.")]
   [StringLength(300, MinimumLength = 2, ErrorMessage = "Описание должно быть от 2 до 300 символов.")]
   public string Description { get; set; } = string.Empty;

   public List<SelectListItem> ClientOptions { get; set; } = [];

   public List<SelectListItem> ApartmentOptions { get; set; } = [];
}
