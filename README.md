# HAMS - Health Appointment Management System (starter template)

ASP.NET Core MVC (C#) + Supabase PostgreSQL. Includes the **home page**, a shared layout with a
role-based menu, the 6 model classes from the report, the database context and an ID generator.

## 1. Create the database (once)
1. Supabase Dashboard > SQL Editor > New query.
2. Paste everything from `Database/hams_supabase_schema.sql` and click **Run**.
3. Check Table Editor: users, specialization, doctor, availability, appointment, notification.
   Demo accounts all use the password `Password@123`.

## 2. Open and run the project
Open this folder in VS Code, then in the terminal:

```bash
dotnet --version                                   # should start with 10 (see note below)
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=<host>;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=Require;Trust Server Certificate=true"
dotnet dev-certs https --trust                     # first time only
dotnet watch run
```

Then open https://localhost:7100.

**Connection string:** in Supabase click **Connect**, choose the *Session pooler* and copy the
host, user (looks like `postgres.xxxxxxxx`) and password into the key=value format above.
Never put the password in `appsettings.json` or commit it to Git.

**Version note:** if `dotnet --version` starts with 8 or 9, change `<TargetFramework>` in `HAMS.csproj`
to `net8.0` or `net9.0`.

If the database is not connected yet, the home page still works and shows default specializations.
Once it is connected, the specializations and the doctor count come from Supabase.

## 3. Project map
| Folder / file | What it is |
|---|---|
| `Program.cs` | App setup: database, cookie login, routes |
| `Models/` | One class per table (names are mapped to the Supabase columns with attributes) |
| `Data/AppDbContext.cs` | Database access (database-first: **do not use EF migrations**) |
| `Services/IdGenerator.cs` | Gets the next ID, e.g. `await ids.NextUserIdAsync(Roles.Patient)` |
| `Controllers/` | `HomeController` is finished. `Doctors`, `Booking`, `Account` are placeholders |
| `Views/Shared/_Layout.cshtml` | Navigation bar and footer. Menu changes by role (Patient / Doctor / Admin) |
| `Views/Home/Index.cshtml` | The home page |
| `wwwroot/css/site.css` | All styling (same colours as the Figma screens) |

## 4. Suggested build order (matches your 7 iterations)
1. Register and login (`AccountController`): hash passwords with BCrypt (`dotnet add package BCrypt.Net-Next`),
   then `HttpContext.SignInAsync(...)` with a role claim. The demo data already uses bcrypt hashes.
2. Find Doctors and Doctor Details (`DoctorsController`).
3. Book appointment and Quick Booking (`BookingController`).
4. My Appointments, then Doctor schedule/appointments, then Admin pages.
5. Email notifications (`dotnet add package MailKit`) and reports.
