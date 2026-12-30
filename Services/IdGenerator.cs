using HAMS.Data;
using Microsoft.EntityFrameworkCore;

namespace HAMS.Services;

// Asks the database for the next ID in the format from the report's code design,
// e.g. USR-P-00001, DOC-00001, SLT-000001, APT-261122-0001.
// Usage:  user.UserId = await _ids.NextUserIdAsync(Roles.Patient);
public class IdGenerator
{
    private readonly AppDbContext _db;
    public IdGenerator(AppDbContext db) => _db = db;

    public Task<string> NextUserIdAsync(string role) =>
        _db.Database.SqlQuery<string>($"SELECT public.new_user_id({role}) AS \"Value\"").FirstAsync();

    public Task<string> NextSpecializationIdAsync() =>
        _db.Database.SqlQuery<string>($"SELECT public.new_specialization_id() AS \"Value\"").FirstAsync();

    public Task<string> NextDoctorIdAsync() =>
        _db.Database.SqlQuery<string>($"SELECT public.new_doctor_id() AS \"Value\"").FirstAsync();

    public Task<string> NextSlotIdAsync() =>
        _db.Database.SqlQuery<string>($"SELECT public.new_slot_id() AS \"Value\"").FirstAsync();

    public Task<string> NextAppointmentIdAsync() =>
        _db.Database.SqlQuery<string>($"SELECT public.new_appointment_id() AS \"Value\"").FirstAsync();

    public Task<string> NextNotificationIdAsync() =>
        _db.Database.SqlQuery<string>($"SELECT public.new_notification_id() AS \"Value\"").FirstAsync();

    internal string GenerateSpecializationId()
    {
        throw new NotImplementedException();
    }
}
