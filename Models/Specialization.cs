using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HAMS.Models;

[Table("specialization")]
public class Specialization
{
    [Key, Column("specialization_id"), StringLength(7)]
    public string SpecializationId { get; set; } = string.Empty;

    [Column("specialization_name"), Required, StringLength(50)]
    public string SpecializationName { get; set; } = string.Empty;
}
