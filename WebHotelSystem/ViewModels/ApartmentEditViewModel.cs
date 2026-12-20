using System.ComponentModel.DataAnnotations;

namespace WebHotelSystem.ViewModels;

public class ApartmentEditViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Range(100, 999, ErrorMessage = "Apartment number must be 3 digits")]
    public int AppNumber { get; set; }

    public bool IsReady { get; set; }
}