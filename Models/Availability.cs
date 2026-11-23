using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("availability")]
public class Availability
{
    [Key, Column("slot_id"), StringLength(10)]
    public string SlotId { get; set; } = string.Empty;

    [Column("doctor_id"), Required, StringLength(9)]
    public string DoctorId { get; set; } = string.Empty;

    [Column("slot_date")]
    public DateOnly SlotDate { get; set; }

    [Column("start_time")]
    public TimeOnly StartTime { get; set; }

    [Column("end_time")]
    public TimeOnly EndTime { get; set; }

    [Column("slot_status"), Required, StringLength(20)]
    public string SlotStatus { get; set; } = Models.SlotStatus.Available;

    [ForeignKey(nameof(DoctorId))]
    public Doctor? Doctor { get; set; }
}
