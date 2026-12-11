using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("users")]
public class User
{
    [Key, Column("user_id"), StringLength(11)]
    public string UserId { get; set; } = string.Empty;

    [Column("full_name"), Required, StringLength(50)]
    public string FullName { get; set; } = string.Empty;

    [Column("email"), Required, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Column("password_hash"), Required, StringLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("role"), Required, StringLength(20)]
    public string Role { get; set; } = Roles.Patient;

    [Column("phone"), Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Column("account_status"), Required, StringLength(20)]
    public string AccountStatus { get; set; } = "Active";

    [Column("created_at", TypeName = "timestamp with time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("email_verified", TypeName = "boolean")]
    public bool email_verified { get; set; }

    [Column("token", TypeName = "varchar(255)")]
    public string? token { get; set; }

    [Column("token_expiry", TypeName = "timestamp")]
    public DateTime? token_expiry { get; set; }
}
