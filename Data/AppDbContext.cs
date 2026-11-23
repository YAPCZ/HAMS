using HAMS.Models;
using Microsoft.EntityFrameworkCore;

namespace HAMS.Data;

// Database-first: the tables already exist in Supabase (hams_supabase_schema.sql).
// Table/column names are mapped with attributes on the model classes, so do NOT use EF migrations.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Availability> Availabilities => Set<Availability>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Notification> Notifications => Set<Notification>();
}
