namespace WebHotelSystem.ViewModels;

public class CleaningListItemViewModel
{
    public int Id { get; set; }

    public int AppNumb { get; set; }

    public string CleaningStatus { get; set; } = string.Empty;

    public string? RealisedBy { get; set; }

    public DateTime UpdatedAt { get; set; }
}