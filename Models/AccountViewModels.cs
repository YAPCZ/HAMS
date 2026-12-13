using System.ComponentModel.DataAnnotations;

namespace HAMS.Models;

// Data typed into the login form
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

// Data typed into the patient registration form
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

// Data typed into the forgot password form
public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address, e.g. aina@gmail.com.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}

// Data typed into the reset password form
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

// Data displayed on the profile page
public class ProfileViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(50, ErrorMessage = "Full name cannot be longer than 50 characters.")]   // was 100; the DB column is varchar(50)
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your phone number.")]
    [RegularExpression(@"^(\+?6)?01\d[\s-]?\d{3,4}[\s-]?\d{4}$",
        ErrorMessage = "Please enter a valid Malaysian mobile number, e.g. 0123456789.")]   // same rule as registration
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; }              // read-only
    public bool EmailVerified { get; set; }        // read-only
    public string Role { get; set; }               // read-only
    public DateTime CreatedAt { get; set; }        // read-only
    public string? Specialization { get; set; }    // doctor only, read-only
    public string? LicenseNo { get; set; }         // doctor only, read-only
    public ChangePasswordViewModel Password { get; set; } = new();
}

public class ChangePasswordViewModel
{
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; }

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one letter and one number.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; }
}