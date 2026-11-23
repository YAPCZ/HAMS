using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("notification")]
public class Notification
{
    [Key, Column("notification_id"), StringLength(15)]
    public string NotificationId { get; set; } = string.Empty;

    [Column("appointment_id"), Required, StringLength(15)]
    public string AppointmentId { get; set; } = string.Empty;

    [Column("notification_type"), Required, StringLength(30)]
    public string NotificationType { get; set; } = Models.NotificationType.BookingConfirmation;

    [Column("status"), Required, StringLength(10)]
    public string Status { get; set; } = "Pending";

    [Column("sent_at", TypeName = "timestamp with time zone")]
    public DateTime? SentAt { get; set; }

    [ForeignKey(nameof(AppointmentId))]
    public Appointment? Appointment { get; set; }
}
