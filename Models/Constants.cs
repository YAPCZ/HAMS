namespace HAMS.Models;

public static class Roles
{
    public const string Patient = "Patient";
    public const string Doctor = "Doctor";
    public const string Admin = "Admin";
}

public static class AppointmentStatus
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class SlotStatus
{
    public const string Available = "Available";
    public const string Booked = "Booked";
    public const string Unavailable = "Unavailable";
}

public static class NotificationType
{
    public const string BookingConfirmation = "Booking Confirmation";
    public const string Reminder = "Appointment Reminder";
    public const string Cancelled = "Appointment Cancelled";
    public const string Rescheduled = "Appointment Rescheduled";
}
