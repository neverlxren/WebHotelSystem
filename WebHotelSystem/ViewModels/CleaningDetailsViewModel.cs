namespace WebHotelSystem.ViewModels;

public class CleaningDetailsViewModel
{
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public string CleaningStatus { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string? RealisedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
}