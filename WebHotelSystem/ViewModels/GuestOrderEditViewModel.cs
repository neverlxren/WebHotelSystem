using System.ComponentModel.DataAnnotations;

namespace WebHotelSystem.ViewModels;

public class GuestOrderEditViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public string GuestName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Выберите статус заявки.")]
    [StringLength(32)]
    public string OrderStatus { get; set; } = string.Empty;

    [StringLength(32, ErrorMessage = "Имя исполнителя не должно превышать 32 символа.")]
    public string? RealisedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
}