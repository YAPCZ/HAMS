namespace HAMS.Models;

public class HomeViewModel
{
    public List<string> Specialties { get; set; } = new();
    public int DoctorCount { get; set; }

    // true when the numbers/specialties were really read from Supabase
    public bool FromDatabase { get; set; }
}
