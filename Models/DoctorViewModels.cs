using System.ComponentModel.DataAnnotations;

namespace HAMS.Models;

// The "Add / edit doctor" form
public class DoctorForm
{
    public string? DoctorId { get; set; }   // empty when adding a new doctor

    [Required(ErrorMessage = "Please enter the full name.")]
    [StringLength(50, ErrorMessage = "Full name cannot be longer than 50 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Please enter the email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(254)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter the phone number.")]
    [RegularExpression(@"^(\+?6)?01\d[\s-]?\d{3,4}[\s-]?\d{4}$",
        ErrorMessage = "Please enter a valid Malaysian mobile number, e.g. 0123456789.")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Please choose a specialization.")]
    [Display(Name = "Specialization")]
    public string SpecializationId { get; set; } = "";

    [Required(ErrorMessage = "Please enter the license number.")]
    [StringLength(30, ErrorMessage = "License number cannot be longer than 30 characters.")]
    [Display(Name = "License no")]
    public string LicenseNo { get; set; } = "";
}

// Everything shown on the Manage Doctors page
public class DoctorsPageViewModel
{
    public string? Search { get; set; }
    public DoctorForm Form { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();
    public List<Specialization> Specializations { get; set; } = new();
}