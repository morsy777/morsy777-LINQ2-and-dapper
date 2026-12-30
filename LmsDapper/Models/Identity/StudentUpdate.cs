namespace LmsDapper.Models.Identity;

public class StudentUpdate
{
    public string StudentNumber { get; set; } = null!;
    public decimal? CurrentGpa { get; set; }
    public string? EmergencyContactPhone { get; set; }
}