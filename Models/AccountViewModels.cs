using System.ComponentModel.DataAnnotations;

namespace HAMS.Models;

// Data typed into the login form (FR-01, FR-10, FR-15). Screen design 4.2.1.1.
public class LoginViewModel
{
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address, e.g. aina@gmail.com.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    // The page the user tried to open before being sent to login
    public string? ReturnUrl { get; set; }
}

// Data typed into the patient registration form (FR-01). Screen design 4.2.1.1.
public class RegisterViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(50, ErrorMessage = "Full name cannot be longer than 50 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address, e.g. aina@gmail.com.")]
    [StringLength(254, ErrorMessage = "Email address is too long.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    // Malaysian mobile number: 0123456789, 012-3456789, 011-23456789, 012 345 6789 or +60123456789
    [Required(ErrorMessage = "Please enter your phone number.")]
    [RegularExpression(@"^(\+?6)?01\d[\s-]?\d{3,4}[\s-]?\d{4}$",
        ErrorMessage = "Please enter a valid Malaysian mobile number, e.g. 0123456789.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please create a password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one letter and one number.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address, e.g. aina@gmail.com.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel 
{
    [Required(ErrorMessage = "Please enter your password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one letter and one number.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;
}
