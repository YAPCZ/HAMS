using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("appointment")]
public class Appointment
{
    [Key, Column("appointment_id"), StringLength(15)]
    public string AppointmentId { get; set; } = string.Empty;

    // NULL when the booking is a quick booking (guest without an account)
    [Column("patient_user_id"), StringLength(11)]
    public string? PatientUserId { get; set; }

    [Column("guest_name"), StringLength(50)]
    public string? GuestName { get; set; }

    [Column("guest_email"), StringLength(254)]
    public string? GuestEmail { get; set; }

    [Column("guest_phone"), StringLength(20)]
    public string? GuestPhone { get; set; }

    [Column("slot_id"), Required, StringLength(10)]
    public string SlotId { get; set; } = string.Empty;

    [Column("appointment_status"), Required, StringLength(20)]
    public string AppointmentStatus { get; set; } = Models.AppointmentStatus.Pending;

    [Column("created_at", TypeName = "timestamp with time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(PatientUserId))]
    public User? Patient { get; set; }

    [ForeignKey(nameof(SlotId))]
    public Availability? Slot { get; set; }
}
