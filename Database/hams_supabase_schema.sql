-- =====================================================================
-- Health Appointment Management System (HAMS) - Supabase / PostgreSQL
-- Run this whole file once in:  Supabase Dashboard > SQL Editor > New query
-- Based on report section 4.1.2 (Table Design)
-- =====================================================================
-- To start over while developing, uncomment and run this first:
-- drop table if exists public.notification, public.appointment, public.availability,
--   public.doctor, public.specialization, public.users, public.id_counter cascade;

create extension if not exists pgcrypto with schema extensions;

-- ---------------------------------------------------------------------
-- 1. ID generators (Code design in the report)
--    USR-P-00001 | SPC-001 | DOC-00001 | SLT-000001
--    APT-YYMMDD-0001 | NTF-YYMMDD-0001  (number restarts every day)
-- ---------------------------------------------------------------------
create sequence if not exists public.seq_user_p;
create sequence if not exists public.seq_user_d;
create sequence if not exists public.seq_user_a;
create sequence if not exists public.seq_specialization;
create sequence if not exists public.seq_doctor;
create sequence if not exists public.seq_slot;

-- one row per prefix per day, used for the APT / NTF daily running number
create table if not exists public.id_counter (
  prefix      varchar(3) not null,
  day_key     varchar(6) not null,
  last_value  integer    not null default 0,
  primary key (prefix, day_key)
);

create or replace function public.next_daily_id(p_prefix text)
returns text language plpgsql set search_path = public as $$
declare
  d text := to_char(now() at time zone 'Asia/Kuala_Lumpur', 'YYMMDD');
  n integer;
begin
  insert into public.id_counter as c (prefix, day_key, last_value)
  values (p_prefix, d, 1)
  on conflict (prefix, day_key) do update set last_value = c.last_value + 1
  returning c.last_value into n;
  return p_prefix || '-' || d || '-' || lpad(n::text, 4, '0');
end $$;

-- ---------------------------------------------------------------------
-- 2. Tables
-- ---------------------------------------------------------------------
create table public.users (
  user_id         varchar(11)  primary key,
  full_name       varchar(50)  not null,
  email           varchar(254) not null unique,
  password_hash   varchar(255) not null,            -- added: needed for login (see notes)
  role            varchar(20)  not null check (role in ('Patient','Doctor','Admin')),
  phone           varchar(20)  not null,
  account_status  varchar(20)  not null default 'Active'
                  check (account_status in ('Active','Inactive')),
  created_at      timestamptz  not null default now()
);

create table public.specialization (
  specialization_id    varchar(7)  primary key,
  specialization_name  varchar(50) not null unique
);

create table public.doctor (
  doctor_id          varchar(9)  primary key,
  user_id            varchar(11) not null unique references public.users(user_id),
  specialization_id  varchar(7)  not null references public.specialization(specialization_id),
  license_no         varchar(30) not null unique
);

create table public.availability (
  slot_id      varchar(10) primary key,
  doctor_id    varchar(9)  not null references public.doctor(doctor_id),
  slot_date    date        not null,
  start_time   time        not null,
  end_time     time        not null,
  slot_status  varchar(20) not null default 'Available'
               check (slot_status in ('Available','Booked','Unavailable')),
  check (end_time > start_time),
  unique (doctor_id, slot_date, start_time)          -- a doctor cannot have duplicate slots
);

create table public.appointment (
  appointment_id      varchar(15) primary key,
  patient_user_id     varchar(11) references public.users(user_id),   -- NULL for quick booking
  guest_name          varchar(50),
  guest_email         varchar(254),
  guest_phone         varchar(20),
  slot_id             varchar(10) not null references public.availability(slot_id),
  appointment_status  varchar(20) not null default 'Pending'
                      check (appointment_status in ('Pending','Confirmed','Completed','Cancelled')),
  created_at          timestamptz not null default now(),
  -- registered patient OR a complete guest (quick booking without an account)
  check (patient_user_id is not null
         or (guest_name is not null and guest_email is not null and guest_phone is not null))
);

-- a slot can only have ONE live appointment (cancelled ones free the slot again)
create unique index ux_appointment_live_slot
  on public.appointment (slot_id) where appointment_status <> 'Cancelled';

create table public.notification (
  notification_id    varchar(15) primary key,
  appointment_id     varchar(15) not null references public.appointment(appointment_id) on delete cascade,
  notification_type  varchar(30) not null
                     check (notification_type in ('Booking Confirmation','Appointment Reminder',
                                                  'Appointment Cancelled','Appointment Rescheduled')),
  status             varchar(10) not null default 'Pending'
                     check (status in ('Pending','Sent','Failed')),
  sent_at            timestamptz default now()
);

create index ix_doctor_specialization  on public.doctor (specialization_id);
create index ix_availability_search    on public.availability (doctor_id, slot_date, slot_status);
create index ix_appointment_patient    on public.appointment (patient_user_id);
create index ix_notification_appt      on public.notification (appointment_id);

-- ---------------------------------------------------------------------
-- 3. Auto-generate the primary keys when the app does not supply one
-- ---------------------------------------------------------------------
-- Functions the ASP.NET app can call to get the next ID (also used by the triggers below)
create or replace function public.new_user_id(p_role text) returns text
language plpgsql set search_path = public as $$
begin
  return 'USR-' ||
    case p_role when 'Patient' then 'P' when 'Doctor' then 'D' else 'A' end || '-' ||
    lpad(nextval((case p_role when 'Patient' then 'public.seq_user_p'
                              when 'Doctor'  then 'public.seq_user_d'
                              else 'public.seq_user_a' end)::regclass)::text, 5, '0');
end $$;

create or replace function public.new_specialization_id() returns text
language sql set search_path = public as $$
  select 'SPC-' || lpad(nextval('public.seq_specialization')::text, 3, '0') $$;

create or replace function public.new_doctor_id() returns text
language sql set search_path = public as $$
  select 'DOC-' || lpad(nextval('public.seq_doctor')::text, 5, '0') $$;

create or replace function public.new_slot_id() returns text
language sql set search_path = public as $$
  select 'SLT-' || lpad(nextval('public.seq_slot')::text, 6, '0') $$;

create or replace function public.new_appointment_id() returns text
language sql set search_path = public as $$
  select public.next_daily_id('APT') $$;

create or replace function public.new_notification_id() returns text
language sql set search_path = public as $$
  select public.next_daily_id('NTF') $$;

-- Triggers: fill the ID automatically if an INSERT does not supply one
create or replace function public.trg_set_user_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.user_id is null or new.user_id = '' then new.user_id := public.new_user_id(new.role); end if;
  return new;
end $$;

create or replace function public.trg_set_specialization_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.specialization_id is null or new.specialization_id = '' then new.specialization_id := public.new_specialization_id(); end if;
  return new;
end $$;

create or replace function public.trg_set_doctor_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.doctor_id is null or new.doctor_id = '' then new.doctor_id := public.new_doctor_id(); end if;
  return new;
end $$;

create or replace function public.trg_set_slot_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.slot_id is null or new.slot_id = '' then new.slot_id := public.new_slot_id(); end if;
  return new;
end $$;

create or replace function public.trg_set_appointment_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.appointment_id is null or new.appointment_id = '' then new.appointment_id := public.new_appointment_id(); end if;
  return new;
end $$;

create or replace function public.trg_set_notification_id() returns trigger
language plpgsql set search_path = public as $$
begin
  if new.notification_id is null or new.notification_id = '' then new.notification_id := public.new_notification_id(); end if;
  return new;
end $$;

create trigger set_user_id           before insert on public.users          for each row execute function public.trg_set_user_id();
create trigger set_specialization_id before insert on public.specialization for each row execute function public.trg_set_specialization_id();
create trigger set_doctor_id         before insert on public.doctor         for each row execute function public.trg_set_doctor_id();
create trigger set_slot_id           before insert on public.availability   for each row execute function public.trg_set_slot_id();
create trigger set_appointment_id    before insert on public.appointment    for each row execute function public.trg_set_appointment_id();
create trigger set_notification_id   before insert on public.notification   for each row execute function public.trg_set_notification_id();

-- ---------------------------------------------------------------------
-- 4. Security: block Supabase's public REST API (anon / authenticated keys).
--    Your ASP.NET app connects with the database connection string as the
--    'postgres' role, which bypasses RLS, so the app is NOT affected.
-- ---------------------------------------------------------------------
alter table public.users          enable row level security;
alter table public.specialization enable row level security;
alter table public.doctor         enable row level security;
alter table public.availability   enable row level security;
alter table public.appointment    enable row level security;
alter table public.notification   enable row level security;
alter table public.id_counter     enable row level security;

-- ---------------------------------------------------------------------
-- 5. Demo data (IDs follow the report's sample records)
--    Every demo account has the password:  Password@123   (bcrypt hashed)
-- ---------------------------------------------------------------------
insert into public.specialization (specialization_id, specialization_name) values
 ('SPC-001','General Medicine'), ('SPC-002','Cardiology'), ('SPC-003','Dermatology'),
 ('SPC-004','Pediatrics'),       ('SPC-005','Orthopedics');

insert into public.users (user_id, full_name, email, password_hash, role, phone, account_status, created_at) values
 ('USR-P-00001','Aina Rahman',      'aina@gmail.com',   extensions.crypt('Password@123', extensions.gen_salt('bf')),'Patient','0123456789','Active','2026-10-01 09:30:00+08'),
 ('USR-P-00002','Daniel Lim',       'daniel@gmail.com', extensions.crypt('Password@123', extensions.gen_salt('bf')),'Patient','0116884245','Active','2026-10-02 10:15:00+08'),
 ('USR-D-00001','Dr. Sarah Tan',    'sarah@gmail.com',  extensions.crypt('Password@123', extensions.gen_salt('bf')),'Doctor', '0196754460','Active','2026-10-03 08:45:00+08'),
 ('USR-D-00002','Dr. Amir Lee',     'amir@gmail.com',   extensions.crypt('Password@123', extensions.gen_salt('bf')),'Doctor', '0184885758','Active','2026-10-04 11:20:00+08'),
 ('USR-A-00001','Admin User',       'admin@email.com',  extensions.crypt('Password@123', extensions.gen_salt('bf')),'Admin',  '0124336789','Active','2026-10-05 14:00:00+08'),
 ('USR-D-00003','Dr. Wong Mei Ling','meiling@gmail.com',extensions.crypt('Password@123', extensions.gen_salt('bf')),'Doctor', '0172233445','Active','2026-10-05 15:00:00+08'),
 ('USR-D-00004','Dr. Priya Nair',   'priya@gmail.com',  extensions.crypt('Password@123', extensions.gen_salt('bf')),'Doctor', '0165566778','Active','2026-10-05 15:10:00+08'),
 ('USR-D-00005','Dr. Kevin Ong',    'kevin@gmail.com',  extensions.crypt('Password@123', extensions.gen_salt('bf')),'Doctor', '0139988776','Active','2026-10-05 15:20:00+08');

insert into public.doctor (doctor_id, user_id, specialization_id, license_no) values
 ('DOC-00001','USR-D-00001','SPC-001','MMC123456'),
 ('DOC-00002','USR-D-00002','SPC-002','MMC123457'),
 ('DOC-00003','USR-D-00003','SPC-003','MMC123458'),
 ('DOC-00004','USR-D-00004','SPC-004','MMC246890'),
 ('DOC-00005','USR-D-00005','SPC-005','MMC570915');

insert into public.availability (slot_id, doctor_id, slot_date, start_time, end_time, slot_status) values
 ('SLT-000001','DOC-00001','2026-11-10','09:00','09:30','Booked'),
 ('SLT-000002','DOC-00002','2026-11-10','09:30','10:00','Booked'),
 ('SLT-000003','DOC-00003','2026-11-11','10:00','10:30','Booked'),
 ('SLT-000004','DOC-00004','2026-11-11','11:00','11:30','Booked'),
 ('SLT-000005','DOC-00005','2026-11-12','14:00','14:30','Available'),
 ('SLT-000006','DOC-00001','2026-11-10','09:30','10:00','Available'),
 ('SLT-000007','DOC-00001','2026-11-10','10:00','10:30','Available'),
 ('SLT-000008','DOC-00002','2026-11-10','10:00','10:30','Available'),
 ('SLT-000009','DOC-00003','2026-11-11','10:30','11:00','Unavailable'),
 ('SLT-000010','DOC-00005','2026-11-12','14:30','15:00','Available');

insert into public.appointment
  (appointment_id, patient_user_id, guest_name, guest_email, guest_phone, slot_id, appointment_status, created_at) values
 ('APT-261001-0001','USR-P-00001',NULL,            NULL,              NULL,        'SLT-000001','Confirmed','2026-10-01 09:30:00+08'),
 ('APT-261002-0001',NULL,         'Daniel Lim',    'daniel@gmail.com','0116884245','SLT-000002','Pending',  '2026-10-02 10:15:00+08'),
 ('APT-261003-0001','USR-P-00002',NULL,            NULL,              NULL,        'SLT-000003','Confirmed','2026-10-03 08:45:00+08'),
 ('APT-261004-0001',NULL,         'Tan Chee Keong','amir@gmail.com',  '0184885758','SLT-000004','Completed','2026-10-04 11:20:00+08'),
 ('APT-261005-0001','USR-P-00001',NULL,            NULL,              NULL,        'SLT-000005','Cancelled','2026-10-05 14:00:00+08');

insert into public.notification (notification_id, appointment_id, notification_type, status, sent_at) values
 ('NTF-261001-0001','APT-261001-0001','Booking Confirmation',   'Sent',   '2026-10-01 09:30:00+08'),
 ('NTF-261002-0001','APT-261002-0001','Appointment Reminder',   'Pending','2026-10-02 10:15:00+08'),
 ('NTF-261003-0001','APT-261003-0001','Appointment Cancelled',  'Sent',   '2026-10-03 08:45:00+08'),
 ('NTF-261004-0001','APT-261004-0001','Appointment Rescheduled','Sent',   '2026-10-04 11:20:00+08'),
 ('NTF-261005-0001','APT-261005-0001','Booking Confirmation',   'Sent',   '2026-10-05 14:00:00+08');

-- move the counters past the demo rows so new IDs continue from the next number
select setval('public.seq_user_p', 2),  setval('public.seq_user_d', 5), setval('public.seq_user_a', 1),
       setval('public.seq_specialization', 5), setval('public.seq_doctor', 5), setval('public.seq_slot', 10);
