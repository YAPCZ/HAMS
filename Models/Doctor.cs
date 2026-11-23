using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("doctor")]
public class Doctor
{
    [Key, Column("doctor_id"), StringLength(9)]
    public string DoctorId { get; set; } = string.Empty;

    [Column("user_id"), Required, StringLength(11)]
    public string UserId { get; set; } = string.Empty;

    [Column("specialization_id"), Required, StringLength(7)]
    public string SpecializationId { get; set; } = string.Empty;

    [Column("license_no"), Required, StringLength(30)]
    public string LicenseNo { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(SpecializationId))]
    public Specialization? Specialization { get; set; }
}
