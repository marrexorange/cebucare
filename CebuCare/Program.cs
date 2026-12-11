#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Spectre.Console;


// ============================================================
//  MODELS
// ============================================================

class User
{
    public string Username { get; set; }
    public string Password { get; set; }
    public string Role { get; set; }
    public string Specialty { get; set; }
    public string FullName { get; set; }    // patients only
    public int Age { get; set; }            // patients only

    public User(string username, string password, string role,
        string specialty = "", string fullName = "", int age = 0)
    {
        Username = username;
        Password = password;
        Role = role;
        Specialty = specialty ?? "";
        FullName = fullName ?? "";
        Age = age;
    }
}

class Hospital
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Location { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Contact { get; set; }
    public string Specialties { get; set; }
    public bool HasEmergencyServices { get; set; }
    public bool IsAvailable { get; set; }
    public int Beds { get; set; }

    public Hospital(int id, string name, string location,
        double latitude, double longitude, string contact,
        string specialties, bool hasEmergencyServices,
        bool isAvailable, int beds)
    {
        Id = id;
        Name = name;
        Location = location;
        Latitude = latitude;
        Longitude = longitude;
        Contact = contact;
        Specialties = specialties;
        HasEmergencyServices = hasEmergencyServices;
        IsAvailable = isAvailable;
        Beds = beds;
    }
}

class Patient
{
    public int Id { get; set; }
    public int HospitalId { get; set; }
    public string Name { get; set; }
    public int Age { get; set; }
    public string Condition { get; set; }
    public string Room { get; set; }
    public string DateAdmitted { get; set; }
    public string AttendingDoctor { get; set; }
    public string Field { get; set; }

    public Patient(int id, int hospitalId, string name, int age,
        string condition, string room, string dateAdmitted,
        string attendingDoctor, string field)
    {
        Id = id;
        HospitalId = hospitalId;
        Name = name;
        Age = age;
        Condition = condition;
        Room = room;
        DateAdmitted = dateAdmitted;
        AttendingDoctor = attendingDoctor ?? "";
        Field = field ?? "";
    }
}

class Feedback
{
    public int Id { get; set; }
    public string Date { get; set; }
    public string Sender { get; set; }
    public string Role { get; set; }
    public string Message { get; set; }
    public bool IsRead { get; set; }

    public Feedback(int id, string date, string sender,
        string role, string message, bool isRead)
    {
        Id = id;
        Date = date;
        Sender = sender;
        Role = role;
        Message = message;
        IsRead = isRead;
    }
}

// A doctor's weekly round: one hospital, one weekday, one time range.
class Schedule
{
    public int Id { get; set; }
    public string DoctorUsername { get; set; }
    public int HospitalId { get; set; }
    public string Day { get; set; }     
    public string Start { get; set; }   
    public string End { get; set; }     

    public Schedule(int id, string doctorUsername, int hospitalId,
        string day, string start, string end)
    {
        Id = id;
        DoctorUsername = doctorUsername;
        HospitalId = hospitalId;
        Day = day;
        Start = start;
        End = end;
    }
}

// A booking made by a patient / guest with a doctor.
class Appointment
{
    public int Id { get; set; }
    public int HospitalId { get; set; }
    public string DoctorUsername { get; set; }
    public string Service { get; set; }
    public string Date { get; set; }          // yyyy-MM-dd
    public string Time { get; set; }          // HH:mm
    public string PatientName { get; set; }
    public int PatientAge { get; set; }
    public string Status { get; set; }        // Booked, Done, Cancelled
    public string PatientUsername { get; set; }

    public Appointment(int id, int hospitalId, string doctorUsername,
        string service, string date, string time,
        string patientName, int patientAge, string status,
        string patientUsername = "")
    {
        Id = id;
        HospitalId = hospitalId;
        DoctorUsername = doctorUsername;
        Service = service;
        Date = date;
        Time = time;
        PatientName = patientName;
        PatientAge = patientAge;
        Status = status;
        PatientUsername = patientUsername ?? "";
    }
}

// A doctor's diagnosis, recorded during an appointment.
class Diagnosis
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string PatientUsername { get; set; }
    public string PatientName { get; set; }
    public string DoctorUsername { get; set; }
    public int HospitalId { get; set; }
    public string Date { get; set; }          // visit date, yyyy-MM-dd
    public string Findings { get; set; }      // the diagnosis
    public string Treatment { get; set; }
    public string Notes { get; set; }

    public Diagnosis(int id, int appointmentId, string patientUsername,
        string patientName, string doctorUsername, int hospitalId,
        string date, string findings, string treatment, string notes)
    {
        Id = id;
        AppointmentId = appointmentId;
        PatientUsername = patientUsername ?? "";
        PatientName = patientName ?? "";
        DoctorUsername = doctorUsername ?? "";
        HospitalId = hospitalId;
        Date = date;
        Findings = findings ?? "";
        Treatment = treatment ?? "";
        Notes = notes ?? "";
    }
}

// One free doctor / hospital / time combination found while booking.
class SlotOption
{
    public User Doctor { get; set; }
    public Hospital Hospital { get; set; }
    public string Time { get; set; }

    public SlotOption(User doctor, Hospital hospital, string time)
    {
        Doctor = doctor;
        Hospital = hospital;
        Time = time;
    }
}

class HospitalResult
{
    public Hospital Hospital { get; set; }
    public double Distance { get; set; }

    public HospitalResult(Hospital hospital, double distance)
    {
        Hospital = hospital;
        Distance = distance;
    }
}

class Place
{
    public string Name;
    public double Lat;
    public double Lon;

    public Place(string name, double lat, double lon)
    {
        Name = name;
        Lat = lat;
        Lon = lon;
    }
}


// ============================================================
//  HELPERS
// ============================================================

class DistanceCalculator
{
    public static double CalculateDistance(
        double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadius = 6371;

        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);

        double a =
            Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
            Math.Cos(ToRadians(lat1)) *
            Math.Cos(ToRadians(lat2)) *
            Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadius * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}

class HospitalFinder
{
    private readonly List<Hospital> hospitals;

    public HospitalFinder(List<Hospital> hospitals)
    {
        this.hospitals = hospitals;
    }

    public List<HospitalResult> FindNearestHospitals(
        double latitude, double longitude)
    {
        return hospitals
            .Select(h => new HospitalResult(
                h,
                DistanceCalculator.CalculateDistance(
                    latitude, longitude, h.Latitude, h.Longitude)))
            .OrderBy(r => r.Distance)
            .ToList();
    }
}

// Time and date helpers for schedules and appointments.
class TimeHelper
{
    // Length of one appointment, in minutes.
    public const int SlotMinutes = 30;

    // "09:30" -> 570. Returns -1 when the text is not a valid time.
    public static int ToMinutes(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return -1;

        string[] p = text.Trim().Split(':');

        if (p.Length != 2)
            return -1;

        if (!int.TryParse(p[0], out int h) || !int.TryParse(p[1], out int m))
            return -1;

        if (h < 0 || h > 23 || m < 0 || m > 59)
            return -1;

        return h * 60 + m;
    }

    // 570 -> "09:30"
    public static string ToTime(int minutes)
    {
        return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
    }

    public static string DateText(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static bool TryParseDate(string text, out DateTime date)
    {
        return DateTime.TryParseExact(text, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}


// ============================================================
//  FILE HANDLING
// ============================================================

class FileHandler
{
    private static string dataFolder;
    private static string hospitalFile;
    private static string userFile;
    private static string patientFile;
    private static string feedbackFile;
    private static string scheduleFile;
    private static string appointmentFile;
    private static string diagnosisFile;

    public static string DataFolder
    {
        get { return dataFolder; }
    }

    public static void InitializeFiles()
    {
        dataFolder = ResolveDataFolder();
        hospitalFile = Path.Combine(dataFolder, "hospitals.txt");
        userFile = Path.Combine(dataFolder, "users.txt");
        patientFile = Path.Combine(dataFolder, "patients.txt");
        feedbackFile = Path.Combine(dataFolder, "feedback.txt");
        scheduleFile = Path.Combine(dataFolder, "schedules.txt");
        appointmentFile = Path.Combine(dataFolder, "appointments.txt");
        diagnosisFile = Path.Combine(dataFolder, "diagnoses.txt");

        
        CreateIfMissing(hospitalFile);
        CreateIfMissing(userFile);
        CreateIfMissing(patientFile);
        CreateIfMissing(scheduleFile);
        CreateIfMissing(appointmentFile);
        CreateIfMissing(diagnosisFile);
        CreateIfMissing(feedbackFile);

        EnsureAdminAccount();
    }

    private static void CreateIfMissing(string path)
    {
        if (!File.Exists(path))
            File.WriteAllText(path, "");
    }

    // Picks the first folder the program can write to.
    private static string ResolveDataFolder()
    {
        string[] candidates = new string[]
        {
            Path.Combine(AppContext.BaseDirectory, "Data"),
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "CebuCare", "Data")
        };

        foreach (string folder in candidates)
        {
            try
            {
                Directory.CreateDirectory(folder);

                string testFile = Path.Combine(folder, ".write_test");
                File.WriteAllText(testFile, "ok");
                File.Delete(testFile);

                return folder;
            }
            catch (Exception)
            {
                
            }
        }

        throw new IOException("No writable folder was found for the data files.");
    }

    
    private const string DefaultAdmin = "admin|admin123|Admin|";

    
    private static void EnsureAdminAccount()
    {
        if (LoadUsers().Any(u => u.Role == "Admin"))
            return;

        List<string> lines = File.ReadAllLines(userFile).ToList();
        lines.Add(DefaultAdmin);
        File.WriteAllLines(userFile, lines);
    }

    private static string[] ReadLines(string path)
    {
        return File.Exists(path) ? File.ReadAllLines(path) : new string[0];
    }

    // Removes characters that would break the pipe-delimited files.
    public static string Clean(string text)
    {
        if (text == null)
            return "";

        return text
            .Replace("|", " ")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();
    }

    public static string NormalizeRole(string role)
    {
        if (role.Equals("admin", StringComparison.OrdinalIgnoreCase))
            return "Admin";

        if (role.Equals("doctor", StringComparison.OrdinalIgnoreCase))
            return "Doctor";

        if (role.Equals("patient", StringComparison.OrdinalIgnoreCase))
            return "Patient";

        return null;
    }

    // ---------- Users ----------

    public static List<User> LoadUsers()
    {
        List<User> users = new List<User>();

        foreach (string line in ReadLines(userFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 3 && parts.Length != 4 && parts.Length != 6)
                continue;

            string role = NormalizeRole(parts[2].Trim());

            if (role == null)
                continue;

            string specialty = parts.Length >= 4 ? parts[3].Trim() : "";
            string fullName = parts.Length == 6 ? parts[4].Trim() : "";

            int age = 0;

            if (parts.Length == 6)
                int.TryParse(parts[5].Trim(), out age);

            users.Add(new User(parts[0].Trim(), parts[1].Trim(), role,
                specialty, fullName, age));
        }

        return users;
    }

    public static void SaveUsers(List<User> users)
    {
        List<string> lines = new List<string>();

        foreach (User u in users)
        {
            lines.Add(string.Join("|",
                Clean(u.Username), Clean(u.Password), u.Role, Clean(u.Specialty),
                Clean(u.FullName), u.Age));
        }

        File.WriteAllLines(userFile, lines);
    }

    // ---------- Hospitals ----------

    public static List<Hospital> LoadHospitals()
    {
        List<Hospital> hospitals = new List<Hospital>();

        foreach (string line in ReadLines(hospitalFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 8 && parts.Length != 10)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);

            bool validLat = double.TryParse(
                parts[3].Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double latitude);

            bool validLon = double.TryParse(
                parts[4].Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double longitude);

            bool validEmergency = bool.TryParse(
                parts[7].Trim(), out bool emergency);

            if (!(validId && validLat && validLon && validEmergency))
                continue;

            bool available = true;
            int beds = 50;

            if (parts.Length == 10)
            {
                bool validAvailable = bool.TryParse(parts[8].Trim(), out available);
                bool validBeds = int.TryParse(parts[9].Trim(), out beds);

                if (!validAvailable || !validBeds || beds < 0)
                    continue;
            }

            hospitals.Add(new Hospital(
                id, parts[1].Trim(), parts[2].Trim(),
                latitude, longitude, parts[5].Trim(),
                parts[6].Trim(), emergency, available, beds));
        }

        return hospitals;
    }

    public static void SaveHospitals(List<Hospital> hospitals)
    {
        List<string> lines = new List<string>();

        foreach (Hospital h in hospitals)
        {
            lines.Add(string.Join("|",
                h.Id,
                Clean(h.Name),
                Clean(h.Location),
                h.Latitude.ToString(CultureInfo.InvariantCulture),
                h.Longitude.ToString(CultureInfo.InvariantCulture),
                Clean(h.Contact),
                Clean(h.Specialties),
                h.HasEmergencyServices ? "true" : "false",
                h.IsAvailable ? "true" : "false",
                h.Beds));
        }

        File.WriteAllLines(hospitalFile, lines);
    }

    // ---------- Patients ----------

    public static List<Patient> LoadPatients()
    {
        List<Patient> patients = new List<Patient>();

        foreach (string line in ReadLines(patientFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length < 7 || parts.Length > 9)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);
            bool validHospital = int.TryParse(parts[1].Trim(), out int hospitalId);
            bool validAge = int.TryParse(parts[3].Trim(), out int age);

            if (validId && validHospital && validAge)
            {
                string attending = parts.Length >= 8 ? parts[7].Trim() : "";
                string field = parts.Length == 9 ? parts[8].Trim() : "";

                patients.Add(new Patient(
                    id, hospitalId, parts[2].Trim(), age,
                    parts[4].Trim(), parts[5].Trim(), parts[6].Trim(),
                    attending, field));
            }
        }

        return patients;
    }

    public static void SavePatients(List<Patient> patients)
    {
        List<string> lines = new List<string>();

        foreach (Patient p in patients)
        {
            lines.Add(string.Join("|",
                p.Id,
                p.HospitalId,
                Clean(p.Name),
                p.Age,
                Clean(p.Condition),
                Clean(p.Room),
                Clean(p.DateAdmitted),
                Clean(p.AttendingDoctor),
                Clean(p.Field)));
        }

        File.WriteAllLines(patientFile, lines);
    }

    // ---------- Feedback ----------

    public static List<Feedback> LoadFeedback()
    {
        List<Feedback> list = new List<Feedback>();

        foreach (string line in ReadLines(feedbackFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 6)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);
            bool validRead = bool.TryParse(parts[5].Trim(), out bool isRead);

            if (validId && validRead)
            {
                list.Add(new Feedback(
                    id, parts[1].Trim(), parts[2].Trim(),
                    parts[3].Trim(), parts[4].Trim(), isRead));
            }
        }

        return list;
    }

    public static void SaveFeedback(List<Feedback> list)
    {
        List<string> lines = new List<string>();

        foreach (Feedback f in list)
        {
            lines.Add(string.Join("|",
                f.Id,
                Clean(f.Date),
                Clean(f.Sender),
                Clean(f.Role),
                Clean(f.Message),
                f.IsRead ? "true" : "false"));
        }

        File.WriteAllLines(feedbackFile, lines);
    }

    // ---------- Schedules ----------
    // id|doctor|hospitalId|day|start|end

    public static List<Schedule> LoadSchedules()
    {
        List<Schedule> list = new List<Schedule>();

        foreach (string line in ReadLines(scheduleFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 6)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);
            bool validHospital = int.TryParse(parts[2].Trim(), out int hospitalId);
            bool validDay = Enum.TryParse(parts[3].Trim(), true, out DayOfWeek day);

            int start = TimeHelper.ToMinutes(parts[4]);
            int end = TimeHelper.ToMinutes(parts[5]);

            if (!validId || !validHospital || !validDay || start < 0 || end <= start)
                continue;

            list.Add(new Schedule(
                id, parts[1].Trim(), hospitalId,
                day.ToString(), parts[4].Trim(), parts[5].Trim()));
        }

        return list;
    }

    public static void SaveSchedules(List<Schedule> list)
    {
        List<string> lines = new List<string>();

        foreach (Schedule s in list)
        {
            lines.Add(string.Join("|",
                s.Id,
                Clean(s.DoctorUsername),
                s.HospitalId,
                Clean(s.Day),
                Clean(s.Start),
                Clean(s.End)));
        }

        File.WriteAllLines(scheduleFile, lines);
    }

    // ---------- Appointments ----------
    // id|hospitalId|doctor|service|date|time|patientName|patientAge|status

    public static List<Appointment> LoadAppointments()
    {
        List<Appointment> list = new List<Appointment>();

        foreach (string line in ReadLines(appointmentFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 9 && parts.Length != 10)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);
            bool validHospital = int.TryParse(parts[1].Trim(), out int hospitalId);
            bool validAge = int.TryParse(parts[7].Trim(), out int age);

            if (!validId || !validHospital || !validAge)
                continue;

            list.Add(new Appointment(
                id, hospitalId, parts[2].Trim(), parts[3].Trim(),
                parts[4].Trim(), parts[5].Trim(), parts[6].Trim(),
                age, parts[8].Trim(),
                parts.Length == 10 ? parts[9].Trim() : ""));
        }

        return list;
    }

    public static void SaveAppointments(List<Appointment> list)
    {
        List<string> lines = new List<string>();

        foreach (Appointment a in list)
        {
            lines.Add(string.Join("|",
                a.Id,
                a.HospitalId,
                Clean(a.DoctorUsername),
                Clean(a.Service),
                Clean(a.Date),
                Clean(a.Time),
                Clean(a.PatientName),
                a.PatientAge,
                Clean(a.Status),
                Clean(a.PatientUsername)));
        }

        File.WriteAllLines(appointmentFile, lines);
    }

    // ---------- Diagnoses ----------
    // id|appointmentId|patientUsername|patientName|doctor|hospitalId|date|findings|treatment|notes

    public static List<Diagnosis> LoadDiagnoses()
    {
        List<Diagnosis> list = new List<Diagnosis>();

        foreach (string line in ReadLines(diagnosisFile))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split('|');

            if (parts.Length != 10)
                continue;

            bool validId = int.TryParse(parts[0].Trim(), out int id);
            bool validAppointment = int.TryParse(parts[1].Trim(), out int appointmentId);
            bool validHospital = int.TryParse(parts[5].Trim(), out int hospitalId);

            if (!validId || !validAppointment || !validHospital)
                continue;

            list.Add(new Diagnosis(
                id, appointmentId, parts[2].Trim(), parts[3].Trim(),
                parts[4].Trim(), hospitalId, parts[6].Trim(),
                parts[7].Trim(), parts[8].Trim(), parts[9].Trim()));
        }

        return list;
    }

    public static void SaveDiagnoses(List<Diagnosis> list)
    {
        List<string> lines = new List<string>();

        foreach (Diagnosis d in list)
        {
            lines.Add(string.Join("|",
                d.Id,
                d.AppointmentId,
                Clean(d.PatientUsername),
                Clean(d.PatientName),
                Clean(d.DoctorUsername),
                d.HospitalId,
                Clean(d.Date),
                Clean(d.Findings),
                Clean(d.Treatment),
                Clean(d.Notes)));
        }

        File.WriteAllLines(diagnosisFile, lines);
    }
}


// ============================================================
//  PROGRAM
// ============================================================

class Program
{
    static readonly Place[] Places = new Place[]
    {
        new Place("Fuente Osmena Circle, Cebu City", 10.3109, 123.8912),
        new Place("Colon Street, Cebu City", 10.2958, 123.9003),
        new Place("Ayala Center Cebu", 10.3180, 123.9054),
        new Place("Cebu IT Park", 10.3281, 123.9058),
        new Place("SM City Cebu", 10.3116, 123.9180),
        new Place("SM Seaside City Cebu", 10.2815, 123.8812),
        new Place("Mandaue City Hall", 10.3236, 123.9419),
        new Place("Lapu-Lapu City Hall", 10.3103, 123.9494),
        new Place("Mactan-Cebu Airport", 10.3073, 123.9790),
        new Place("Talisay City Hall", 10.2447, 123.8494)
    };

    static readonly Color[] Palette = new Color[]
    {
        Color.Aqua, Color.Green, Color.Yellow, Color.Fuchsia,
        Color.Orange1, Color.Blue, Color.Red, Color.Grey
    };

    static readonly string[] Days = new string[]
    {
        "Monday", "Tuesday", "Wednesday", "Thursday",
        "Friday", "Saturday", "Sunday"
    };

    static void Main()
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch (Exception)
        {
        }

        try
        {
            FileHandler.InitializeFiles();
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine("[red]Could not prepare the data files:[/] " + Esc(ex.Message));
            Pause();
            return;
        }

        try
        {
            Console.Title = "CebuCare - Hospital Finder";
        }
        catch (Exception)
        {
        }

        try
        {
            RunApp();
        }
        catch (IOException ex)
        {
            AnsiConsole.MarkupLine("\n[red]File error:[/] " + Esc(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            AnsiConsole.MarkupLine("\n[red]Access denied:[/] " + Esc(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine("\n[red]This program needs an interactive console.[/] " + Esc(ex.Message));
        }

        Pause();
    }

    static void RunApp()
    {
        while (true)
        {
            ClearScreen();
            ShowLogo();

            int choice = Menu("MAIN MENU",
                "Login",
                "Create Patient Account",
                "Exit");

            if (choice == 0)
            {
                User user = Login();

                if (user == null)
                {
                    Error("Maximum login attempts reached.");
                    BackToMenu();
                    continue;
                }

                // Each menu clears the screen and shows "Logged in as ..." at the top
                if (user.Role == "Admin")
                    AdminMenu(user);
                else if (user.Role == "Doctor")
                    DoctorMenu(user);
                else if (user.Role == "Patient")
                    PatientMenu(user);
            }
            else if (choice == 1)
            {
                RegisterPatient();
                BackToMenu();
            }
            else
            {
                ClearScreen();
                AnsiConsole.MarkupLine("[aqua]Thank you for using CebuCare.[/]");
                return;
            }
        }
    }


    // ============================================================
    //  UI HELPERS
    // ============================================================

    static void Pause()
    {
        AnsiConsole.MarkupLine("\n[grey]Press Enter to exit...[/]");

        try
        {
            Console.ReadLine();
        }
        catch (Exception)
        {
        }
    }

    // Escapes text so Spectre does not read [ ] as markup.
    static string Esc(string text)
    {
        return Markup.Escape(text ?? "");
    }

    // Plain-text version for chart labels (charts do not escape markup).
    static string Plain(string text)
    {
        if (text == null)
            return "";

        return text.Replace("[", "(").Replace("]", ")");
    }

    static string Fit(string text, int width)
    {
        if (text == null)
            text = "";

        if (text.Length <= width)
            return text;

        if (width <= 3)
            return text.Substring(0, width);

        return text.Substring(0, width - 3) + "...";
    }

    static bool SameText(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    static void Success(string message)
    {
        AnsiConsole.MarkupLine("\n[green]" + Esc(message) + "[/]");
    }

    static void Warn(string message)
    {
        AnsiConsole.MarkupLine("\n[yellow]" + Esc(message) + "[/]");
    }

    static void Error(string message)
    {
        AnsiConsole.MarkupLine("\n[red]" + Esc(message) + "[/]");
    }

    // Wipes the console, so the next screen shows only its own information.
    static void ClearScreen()
    {
        try
        {
            AnsiConsole.Clear();

            // Some terminals (Windows Terminal, VS Code) keep the old screens above
            // when you scroll up. "\u001b[3J" erases that scroll-back too.
            if (AnsiConsole.Profile.Capabilities.Ansi)
                Console.Write("\u001b[3J");
        }
        catch (Exception)
        {
            // Clearing fails when the output is not a real console window; just skip it.
        }
    }

    // True when the user just chose "< Back" in a list. There is nothing new
    // to read then, so the menu comes back right away without "Press any key".
    static bool wentBack = false;

    // Waits for a key so the result can be read before the menu clears the screen.
    static void BackToMenu()
    {
        if (wentBack)
        {
            wentBack = false;
            return;
        }

        AnsiConsole.MarkupLine("\n[grey]Press any key to go back to the menu...[/]");

        try
        {
            if (Console.IsInputRedirected)
                Console.ReadLine();
            else
                Console.ReadKey(true);
        }
        catch (Exception)
        {
        }
    }

    // The CebuCare logo, shown on the main menu screen.
    static void ShowLogo()
    {
        AnsiConsole.Write(new FigletText("CebuCare").Color(Color.Aqua).Centered());
        AnsiConsole.Write(new Rule("[bold]Hospital Finder for Metro Cebu[/]").RuleStyle("aqua"));
        AnsiConsole.MarkupLine("[grey]Data folder: " + Esc(FileHandler.DataFolder) + "[/]");
    }

    // Shown at the top of the Admin, Doctor and Patient menu screens.
    static void LoggedInAs(User user)
    {
        AnsiConsole.MarkupLine("[grey]Logged in as[/] [bold]" + Esc(user.Username) +
            "[/] [grey](" + Esc(user.Role) + ")[/]");
    }

    // Every screen starts with a header, so the header clears the screen first:
    // only this screen's information is shown, nothing from the screen before.
    static void Header(string title)
    {
        ClearScreen();
        wentBack = false;   // a new screen is showing, so there is something to read

        AnsiConsole.Write(new Rule("[bold aqua]" + Esc(title) + "[/]").RuleStyle("grey"));
    }

    static string Read(string prompt)
    {
        string input = AnsiConsole.Prompt(
            new TextPrompt<string>("[cyan]" + Esc(prompt) + "[/]").AllowEmpty());

        return input == null ? "" : input.Trim();
    }

    static string ReadSecret(string prompt)
    {
        string input = AnsiConsole.Prompt(
            new TextPrompt<string>("[cyan]" + Esc(prompt) + "[/]").Secret().AllowEmpty());

        return input == null ? "" : input.Trim();
    }

    // Arrow-key menu. Returns the index of the chosen option.
    static int Menu(string title, params string[] options)
    {
        wentBack = false;   // a new choice starts here
        AnsiConsole.WriteLine();

        string chosen = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]" + Esc(title) + "[/]")
                .PageSize(12)
                .HighlightStyle(new Style(Color.Aqua))
                .AddChoices(options));

        return Array.IndexOf(options, chosen);
    }

    // Arrow-key list with a Back option. Returns the index, or -1 for Back.
    static int Pick(string title, List<string> labels)
    {
        List<string> choices = labels.Select(Esc).ToList();
        choices.Add("[grey]< Back[/]");

        AnsiConsole.WriteLine();

        string chosen = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]" + Esc(title) + "[/]")
                .PageSize(12)
                .MoreChoicesText("[grey](Move up and down to reveal more)[/]")
                .HighlightStyle(new Style(Color.Aqua))
                .AddChoices(choices));

        int index = choices.IndexOf(chosen);

        if (index == choices.Count - 1)
        {
            wentBack = true;
            return -1;
        }

        return index;
    }

    static Table NewTable(params string[] headers)
    {
        Table table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey);

        foreach (string header in headers)
            table.AddColumn(new TableColumn("[bold aqua]" + Esc(header) + "[/]"));

        return table;
    }

    static BarChart NewBarChart(string title)
    {
        return new BarChart()
            .Width(70)
            .Label("[bold aqua]" + Esc(title) + "[/]")
            .CenterLabel();
    }

    static string StatusMarkup(Hospital h)
    {
        return h.IsAvailable ? "[green]Available[/]" : "[red]Unavailable[/]";
    }

    static string YesNoMarkup(bool value)
    {
        return value ? "[green]Yes[/]" : "[grey]No[/]";
    }

    static string AppointmentStatusMarkup(string status)
    {
        if (status == "Booked") return "[green]Booked[/]";
        if (status == "Done") return "[aqua]Done[/]";
        if (status == "Cancelled") return "[grey]Cancelled[/]";
        return Esc(status);
    }

    // Green when low, yellow when medium, red when high.
    static Color LevelColor(double fraction)
    {
        if (fraction < 0.5) return Color.Green;
        if (fraction < 0.85) return Color.Yellow;
        return Color.Red;
    }

    // Small colored bar for tables.
    static string MiniBar(double fraction, int width)
    {
        if (fraction < 0) fraction = 0;
        if (fraction > 1) fraction = 1;

        int filled = (int)Math.Round(fraction * width);
        if (fraction > 0 && filled == 0) filled = 1;

        string color = fraction < 0.5 ? "green" : (fraction < 0.85 ? "yellow" : "red");

        string bar = "";

        if (filled > 0)
            bar += "[" + color + "]" + new string('\u2588', filled) + "[/]";

        if (width - filled > 0)
            bar += "[grey]" + new string('\u2591', width - filled) + "[/]";

        return bar;
    }

    static string OccupancyMarkup(int count, int beds)
    {
        if (beds <= 0)
            return "[grey]n/a[/]";

        double fraction = (double)count / beds;
        int percent = (int)Math.Round(fraction * 100);

        return MiniBar(fraction, 12) + " " + percent + "%";
    }

    static int CountPatients(List<Patient> patients, int hospitalId)
    {
        return patients.Count(p => p.HospitalId == hospitalId);
    }

    static List<string> HospitalLabels(List<Hospital> hospitals)
    {
        return hospitals
            .Select(h => h.Id + " - " + h.Name + " (" + h.Location + ")")
            .ToList();
    }

    static string HospitalName(List<Hospital> hospitals, int id)
    {
        Hospital h = hospitals.FirstOrDefault(x => x.Id == id);
        return h == null ? "(deleted)" : h.Name;
    }

    static int DayIndex(string day)
    {
        return Array.FindIndex(Days, d => SameText(d, day));
    }

    // ---------- Login ----------

    static User Login()
    {
        List<User> users = FileHandler.LoadUsers();

        Header("LOGIN");

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            string username = Read("Username: ");
            string password = ReadSecret("Password: ");

            User user = users.FirstOrDefault(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                u.Password == password);

            if (user != null)
                return user;

            Error("Invalid username or password. Attempts remaining: " + (3 - attempt));
        }

        return null;
    }

    // ============================================================
    //  ADMIN
    // ============================================================

    static void AdminMenu(User admin)
    {
        while (true)
        {
            ClearScreen();
            LoggedInAs(admin);

            int unread = FileHandler.LoadFeedback().Count(f => !f.IsRead);

            int choice = Menu("ADMIN MENU",
                "Dashboard (charts)",
                "Manage Hospitals",
                "Manage Users",
                unread > 0 ? "View Feedback (" + unread + " new)" : "View Feedback",
                "Logout");

            if (choice == 0)
            {
                Dashboard();
                BackToMenu();
            }
            else if (choice == 1)
                ManageHospitals();      // has its own menu
            else if (choice == 2)
                ManageUsers(admin);     // has its own menu
            else if (choice == 3)
                ViewFeedback();         // has its own menu
            else
                return;
        }
    }

    // ---------- Dashboard (visualization) ----------

    static void Dashboard()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();
        List<Patient> patients = FileHandler.LoadPatients();
        List<User> users = FileHandler.LoadUsers();
        List<Feedback> feedback = FileHandler.LoadFeedback();
        List<Appointment> appointments = FileHandler.LoadAppointments();

        Header("DASHBOARD");

        int available = hospitals.Count(h => h.IsAvailable);
        int unavailable = hospitals.Count - available;
        int unread = feedback.Count(f => !f.IsRead);
        int booked = appointments.Count(a => a.Status == "Booked");

        string summary =
            "[bold]Hospitals:[/]            " + hospitals.Count +
                "  ([green]" + available + " available[/], [red]" + unavailable + " unavailable[/])\n" +
            "[bold]Emergency services:[/]   " + hospitals.Count(h => h.HasEmergencyServices) + " hospital(s)\n" +
            "[bold]Patients admitted:[/]    " + patients.Count + "\n" +
            "[bold]Appointments:[/]         " + appointments.Count +
                "  ([green]" + booked + " booked[/])\n" +
            "[bold]Diagnoses recorded:[/]   " + FileHandler.LoadDiagnoses().Count + "\n" +
            "[bold]Users:[/]                " + users.Count(u => u.Role == "Admin") +
                " admin(s), " + users.Count(u => u.Role == "Doctor") + " doctor(s), " +
                users.Count(u => u.Role == "Patient") + " patient(s)\n" +
            "[bold]Feedback:[/]             " + feedback.Count +
                "  ([yellow]" + unread + " unread[/])";

        AnsiConsole.Write(new Panel(summary)
            .Header("[bold aqua] Summary [/]")
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Aqua));

        // Chart 1: hospital availability
        if (hospitals.Count > 0)
        {
            AnsiConsole.WriteLine();

            BreakdownChart status = new BreakdownChart().Width(70);

            if (available > 0)
                status.AddItem("Available", available, Color.Green);

            if (unavailable > 0)
                status.AddItem("Unavailable", unavailable, Color.Red);

            AnsiConsole.MarkupLine("[bold aqua]Hospital availability[/]");
            AnsiConsole.Write(status);
        }

        // Chart 2: hospitals per city
        var perCity = hospitals
            .GroupBy(h => h.Location.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ToList();

        if (perCity.Count > 0)
        {
            AnsiConsole.WriteLine();

            BarChart cityChart = NewBarChart("Hospitals per city");

            for (int i = 0; i < perCity.Count; i++)
                cityChart.AddItem(Plain(perCity[i].Key), perCity[i].Count(), Palette[i % Palette.Length]);

            AnsiConsole.Write(cityChart);
        }

        // Chart 3: bed occupancy
        var occupied = hospitals
            .Select(h => new { Hospital = h, Count = CountPatients(patients, h.Id) })
            .Where(x => x.Count > 0 && x.Hospital.Beds > 0)
            .OrderByDescending(x => (double)x.Count / x.Hospital.Beds)
            .Take(10)
            .ToList();

        AnsiConsole.WriteLine();

        if (occupied.Count == 0)
        {
            AnsiConsole.MarkupLine("[grey]No patients are admitted, so there is no occupancy chart.[/]");
        }
        else
        {
            BarChart occupancyChart = NewBarChart("Bed occupancy % (green low, yellow medium, red high)");
            occupancyChart.MaxValue = 100;

            foreach (var x in occupied)
            {
                double fraction = (double)x.Count / x.Hospital.Beds;

                occupancyChart.AddItem(
                    Plain(Fit(x.Hospital.Name, 28)) + " (" + x.Count + "/" + x.Hospital.Beds + ")",
                    Math.Round(fraction * 100, 1),
                    LevelColor(fraction));
            }

            AnsiConsole.Write(occupancyChart);
        }

        // Chart 4: most common services
        var services = hospitals
            .SelectMany(h => h.Specialties.Split(';'))
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .Take(8)
            .ToList();

        if (services.Count > 0)
        {
            AnsiConsole.WriteLine();

            BarChart serviceChart = NewBarChart("Most common services (number of hospitals)");

            for (int i = 0; i < services.Count; i++)
                serviceChart.AddItem(Plain(services[i].Key), services[i].Count(), Palette[i % Palette.Length]);

            AnsiConsole.Write(serviceChart);
        }

        // Chart 5: patients per medical field
        var perField = patients
            .Where(p => !string.IsNullOrWhiteSpace(p.Field))
            .GroupBy(p => p.Field.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ToList();

        if (perField.Count > 0)
        {
            AnsiConsole.WriteLine();

            BarChart fieldChart = NewBarChart("Patients per medical field");

            for (int i = 0; i < perField.Count; i++)
                fieldChart.AddItem(Plain(perField[i].Key), perField[i].Count(), Palette[i % Palette.Length]);

            AnsiConsole.Write(fieldChart);
        }

        // Chart 6: appointments by status
        if (appointments.Count > 0)
        {
            AnsiConsole.WriteLine();

            BarChart appointmentChart = NewBarChart("Appointments by status");
            appointmentChart.AddItem("Booked", booked, Color.Green);
            appointmentChart.AddItem("Done", appointments.Count(a => a.Status == "Done"), Color.Aqua);
            appointmentChart.AddItem("Cancelled", appointments.Count(a => a.Status == "Cancelled"), Color.Grey);

            AnsiConsole.Write(appointmentChart);
        }

        // Chart 7: feedback
        AnsiConsole.WriteLine();

        BarChart feedbackChart = NewBarChart("Feedback");
        feedbackChart.AddItem("Unread", unread, Color.Yellow);
        feedbackChart.AddItem("Read", feedback.Count(f => f.IsRead), Color.Green);
        feedbackChart.AddItem("From patients", feedback.Count(f => f.Role == "Guest" || f.Role == "Patient"), Color.Aqua);
        feedbackChart.AddItem("From doctors", feedback.Count(f => f.Role == "Doctor"), Color.Fuchsia);

        AnsiConsole.Write(feedbackChart);
    }

    // ---------- Admin: hospitals ----------

    static void ManageHospitals()
    {
        while (true)
        {
            ClearScreen();

            int choice = Menu("MANAGE HOSPITALS",
                "View Hospital Directory",
                "Add Hospital",
                "Edit Hospital",
                "Delete Hospital",
                "Search Hospital",
                "Back");

            if (choice == 5)
                return;

            if (choice == 0)
                DisplayDirectory(FileHandler.LoadHospitals());
            else if (choice == 1)
                AddHospital();
            else if (choice == 2)
                EditHospital();
            else if (choice == 3)
                DeleteHospital();
            else if (choice == 4)
                SearchHospital();

            BackToMenu();
        }
    }

    static void AddHospital()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        Header("ADD HOSPITAL");

        string name = FileHandler.Clean(Read("Hospital name: "));
        string location = FileHandler.Clean(Read("Location (city): "));

        bool validLat = double.TryParse(
            Read("Latitude: "), NumberStyles.Float,
            CultureInfo.InvariantCulture, out double latitude);

        bool validLon = double.TryParse(
            Read("Longitude: "), NumberStyles.Float,
            CultureInfo.InvariantCulture, out double longitude);

        if (name.Length == 0 || location.Length == 0 ||
            !validLat || !validLon ||
            latitude < -90 || latitude > 90 ||
            longitude < -180 || longitude > 180)
        {
            Error("Invalid hospital information.");
            return;
        }

        string contact = FileHandler.Clean(Read("Contact number: "));
        string specialties = FileHandler.Clean(Read("Specialties (separate using ;): "));

        bool emergency = AnsiConsole.Confirm("Has emergency services?");
        bool available = AnsiConsole.Confirm("Currently available?");

        if (!int.TryParse(Read("Number of beds: "), out int beds) ||
            beds < 0 || beds > 5000)
        {
            Error("Invalid number of beds.");
            return;
        }

        int newId = hospitals.Count == 0 ? 1 : hospitals.Max(h => h.Id) + 1;

        hospitals.Add(new Hospital(
            newId, name, location, latitude, longitude,
            contact, specialties, emergency, available, beds));

        FileHandler.SaveHospitals(hospitals);

        Success("Hospital successfully saved!");
    }

    // Asks for a new value; pressing Enter keeps the current one.
    static string Ask(string label, string current)
    {
        string input = FileHandler.Clean(Read(label + " (" + current + "): "));
        return input.Length == 0 ? current : input;
    }

    static void EditHospital()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals to edit.");
            return;
        }

        int index = Pick("Select a hospital to edit", HospitalLabels(hospitals));

        if (index < 0)
            return;

        Hospital h = hospitals[index];

        Header("EDIT HOSPITAL: " + h.Name.ToUpper());
        AnsiConsole.MarkupLine("[grey]Press Enter to keep the current value shown in ( ).[/]");

        string name = Ask("Name", h.Name);
        string location = Ask("Location", h.Location);
        string contact = Ask("Contact", h.Contact);
        string specialties = Ask("Specialties", h.Specialties);

        string latInput = Read("Latitude (" +
            h.Latitude.ToString(CultureInfo.InvariantCulture) + "): ");
        double latitude = h.Latitude;

        if (latInput.Length > 0 && !double.TryParse(
            latInput, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude))
        {
            Error("Invalid latitude. No changes saved.");
            return;
        }

        string lonInput = Read("Longitude (" +
            h.Longitude.ToString(CultureInfo.InvariantCulture) + "): ");
        double longitude = h.Longitude;

        if (lonInput.Length > 0 && !double.TryParse(
            lonInput, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude))
        {
            Error("Invalid longitude. No changes saved.");
            return;
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
        {
            Error("Coordinates out of range. No changes saved.");
            return;
        }

        bool emergency = AnsiConsole.Confirm("Has emergency services?", h.HasEmergencyServices);
        bool available = AnsiConsole.Confirm("Currently available?", h.IsAvailable);

        string bedsInput = Read("Beds (" + h.Beds + "): ");
        int beds = h.Beds;

        if (bedsInput.Length > 0 &&
            (!int.TryParse(bedsInput, out beds) || beds < 0 || beds > 5000))
        {
            Error("Invalid number of beds. No changes saved.");
            return;
        }

        h.Name = name;
        h.Location = location;
        h.Contact = contact;
        h.Specialties = specialties;
        h.Latitude = latitude;
        h.Longitude = longitude;
        h.HasEmergencyServices = emergency;
        h.IsAvailable = available;
        h.Beds = beds;

        FileHandler.SaveHospitals(hospitals);

        Success("Hospital updated!");
    }

    static void DeleteHospital()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals to delete.");
            return;
        }

        int index = Pick("Select a hospital to delete", HospitalLabels(hospitals));

        if (index < 0)
            return;

        Hospital h = hospitals[index];
        List<Patient> patients = FileHandler.LoadPatients();
        List<Schedule> schedules = FileHandler.LoadSchedules();
        List<Appointment> appointments = FileHandler.LoadAppointments();

        int patientCount = CountPatients(patients, h.Id);
        int slotCount = schedules.Count(s => s.HospitalId == h.Id);
        int bookedCount = appointments.Count(a => a.HospitalId == h.Id && a.Status == "Booked");

        Header("DELETE HOSPITAL");
        AnsiConsole.MarkupLine("[red]This will delete[/] [bold]" + Esc(h.Name) +
            "[/] [red]with " + patientCount + " patient record(s), " +
            slotCount + " doctor time slot(s) and will cancel " +
            bookedCount + " booked appointment(s).[/]");

        if (!AnsiConsole.Confirm("Are you sure?", false))
        {
            Warn("Cancelled.");
            return;
        }

        hospitals.Remove(h);
        patients.RemoveAll(p => p.HospitalId == h.Id);
        schedules.RemoveAll(s => s.HospitalId == h.Id);

        foreach (Appointment a in appointments)
        {
            if (a.HospitalId == h.Id && a.Status == "Booked")
                a.Status = "Cancelled";
        }

        FileHandler.SaveHospitals(hospitals);
        FileHandler.SavePatients(patients);
        FileHandler.SaveSchedules(schedules);
        FileHandler.SaveAppointments(appointments);

        Success("Hospital deleted.");
    }

    static void SearchHospital()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        Header("SEARCH HOSPITAL");

        string search = Read("Enter hospital name: ");

        List<Hospital> matches = hospitals
            .Where(h => h.Name.IndexOf(
                search, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        if (matches.Count == 0)
        {
            Warn("No matching hospital found.");
            return;
        }

        Header("SEARCH RESULTS");

        foreach (Hospital h in matches)
            ShowHospitalDetails(h);
    }

    // ---------- Admin: users ----------

    static void ManageUsers(User currentAdmin)
    {
        while (true)
        {
            ClearScreen();

            int choice = Menu("MANAGE USERS",
                "View Users",
                "Add User",
                "Delete User",
                "Reset Password",
                "Back");

            if (choice == 4)
                return;

            if (choice == 0)
                DisplayUsers(FileHandler.LoadUsers());
            else if (choice == 1)
                AddUser();
            else if (choice == 2)
                DeleteUser(currentAdmin);
            else if (choice == 3)
                ResetPassword();

            BackToMenu();
        }
    }

    static void DisplayUsers(List<User> users)
    {
        Header("USERS");

        Table table = NewTable("No.", "Username", "Role", "Medical field", "Password");

        for (int i = 0; i < users.Count; i++)
        {
            string role = users[i].Role == "Admin"
                ? "[fuchsia]Admin[/]"
                : (users[i].Role == "Patient" ? "[green]Patient[/]" : "[aqua]Doctor[/]");

            string field = users[i].Specialty.Length == 0
                ? "[grey]-[/]"
                : Esc(users[i].Specialty);

            table.AddRow((i + 1).ToString(), Esc(users[i].Username), role, field, "[grey]********[/]");
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Total users: " + users.Count + "[/]");
    }

    static void AddUser()
    {
        List<User> users = FileHandler.LoadUsers();

        Header("ADD USER");

        string username = FileHandler.Clean(Read("Username: "));
        string password = FileHandler.Clean(ReadSecret("Password (min 4 characters): "));

        if (username.Length == 0 || username.Contains(" "))
        {
            Error("Username cannot be empty or contain spaces.");
            return;
        }

        if (password.Length < 4)
        {
            Error("Password must be at least 4 characters.");
            return;
        }

        if (users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
        {
            Error("That username already exists.");
            return;
        }

        int roleChoice = Menu("Choose a role", "Admin", "Doctor");
        string role = roleChoice == 0 ? "Admin" : "Doctor";
        string specialty = "";

        if (role == "Doctor")
        {
            specialty = FileHandler.Clean(Read("Medical field (for example Cardiology): "));

            if (specialty.Length == 0)
            {
                Error("A doctor needs a medical field.");
                return;
            }
        }

        users.Add(new User(username, password, role, specialty));
        FileHandler.SaveUsers(users);

        Success("User added!");
    }

    static void DeleteUser(User currentAdmin)
    {
        List<User> users = FileHandler.LoadUsers();

        int index = Pick("Select a user to delete",
            users.Select(u => u.Username + " (" + u.Role + ")").ToList());

        if (index < 0)
            return;

        User target = users[index];

        Header("DELETE USER: " + target.Username.ToUpper());

        if (target.Username.Equals(currentAdmin.Username, StringComparison.OrdinalIgnoreCase))
        {
            Error("You cannot delete the account you are logged in with.");
            return;
        }

        if (target.Role == "Admin" && users.Count(u => u.Role == "Admin") <= 1)
        {
            Error("You cannot delete the last Admin account.");
            return;
        }

        if (!AnsiConsole.Confirm("Delete [bold]" + Esc(target.Username) + "[/]?", false))
        {
            Warn("Cancelled.");
            return;
        }

        users.Remove(target);
        FileHandler.SaveUsers(users);

        if (target.Role == "Doctor")
            CleanUpDeletedDoctor(target.Username);
        else if (target.Role == "Patient")
            CleanUpDeletedPatient(target.Username);

        Success("User deleted.");
    }

    // Removes a deleted doctor's schedule, cancels their booked
    // appointments and leaves their patients unassigned.
    static void CleanUpDeletedDoctor(string username)
    {
        List<Schedule> schedules = FileHandler.LoadSchedules();
        List<Appointment> appointments = FileHandler.LoadAppointments();
        List<Patient> patients = FileHandler.LoadPatients();

        schedules.RemoveAll(s => SameText(s.DoctorUsername, username));

        foreach (Appointment a in appointments)
        {
            if (SameText(a.DoctorUsername, username) && a.Status == "Booked")
                a.Status = "Cancelled";
        }

        foreach (Patient p in patients)
        {
            if (SameText(p.AttendingDoctor, username))
                p.AttendingDoctor = "";
        }

        FileHandler.SaveSchedules(schedules);
        FileHandler.SaveAppointments(appointments);
        FileHandler.SavePatients(patients);
    }

    // Cancels a deleted patient's booked appointments. Their diagnosis
    // records are kept, because medical records should not disappear.
    static void CleanUpDeletedPatient(string username)
    {
        List<Appointment> appointments = FileHandler.LoadAppointments();

        foreach (Appointment a in appointments)
        {
            if (SameText(a.PatientUsername, username) && a.Status == "Booked")
                a.Status = "Cancelled";
        }

        FileHandler.SaveAppointments(appointments);
    }

    static void ResetPassword()
    {
        List<User> users = FileHandler.LoadUsers();

        int index = Pick("Select a user",
            users.Select(u => u.Username + " (" + u.Role + ")").ToList());

        if (index < 0)
            return;

        Header("RESET PASSWORD: " + users[index].Username.ToUpper());

        string password = FileHandler.Clean(ReadSecret("New password (min 4 characters): "));

        if (password.Length < 4)
        {
            Error("Password must be at least 4 characters.");
            return;
        }

        users[index].Password = password;
        FileHandler.SaveUsers(users);

        Success("Password updated.");
    }

    // ---------- Admin: feedback ----------

    static void ViewFeedback()
    {
        while (true)
        {
            ClearScreen();

            List<Feedback> all = FileHandler.LoadFeedback();
            int unreadCount = all.Count(f => !f.IsRead);

            int choice = Menu(
                "FEEDBACK  (" + all.Count + " total, " + unreadCount + " unread)",
                "View All Feedback",
                "View Unread (marks them as read)",
                "Delete One Feedback",
                "Clear All Read Feedback",
                "Back");

            if (choice == 4)
                return;

            if (choice == 0)
            {
                Header("ALL FEEDBACK");
                PrintFeedback(all);
            }
            else if (choice == 1)
            {
                Header("UNREAD FEEDBACK");

                List<Feedback> unread = all.Where(f => !f.IsRead).ToList();
                PrintFeedback(unread);

                foreach (Feedback f in unread)
                    f.IsRead = true;

                if (unread.Count > 0)
                    FileHandler.SaveFeedback(all);
            }
            else if (choice == 2)
            {
                DeleteOneFeedback(all);
            }
            else if (choice == 3)
            {
                Header("CLEAR READ FEEDBACK");

                int removed = all.RemoveAll(f => f.IsRead);
                FileHandler.SaveFeedback(all);

                Success(removed + " read feedback item(s) cleared.");
            }

            BackToMenu();
        }
    }

    static void DeleteOneFeedback(List<Feedback> all)
    {
        if (all.Count == 0)
        {
            Warn("No feedback to delete.");
            return;
        }

        List<Feedback> newestFirst = all.OrderByDescending(f => f.Id).ToList();

        List<string> labels = newestFirst
            .Select(f => "#" + f.Id + " " + f.Sender + ": " + Fit(f.Message, 40))
            .ToList();

        int index = Pick("Select the feedback to delete", labels);

        if (index < 0)
            return;

        Feedback target = newestFirst[index];

        Header("DELETE FEEDBACK");

        all.Remove(target);
        FileHandler.SaveFeedback(all);

        Success("Feedback #" + target.Id + " deleted.");
    }

    static void PrintFeedback(List<Feedback> list)
    {
        if (list.Count == 0)
        {
            Warn("No feedback to show.");
            return;
        }

        AnsiConsole.WriteLine();

        foreach (Feedback f in list.OrderByDescending(x => x.Id))
        {
            string state = f.IsRead ? "[grey]read[/]" : "[bold yellow]NEW[/]";
            string who = f.Role == "Doctor" ? "[fuchsia]" + Esc(f.Sender) + " (Doctor)[/]"
                                            : "[aqua]" + Esc(f.Sender) + "[/]";

            AnsiConsole.Write(new Panel(Esc(f.Message))
                .Header("#" + f.Id + "  " + state + "  " + who + "  [grey]" + Esc(f.Date) + "[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(f.IsRead ? Color.Grey : Color.Yellow));
        }
    }

    // ============================================================
    //  PATIENT / GUEST
    // ============================================================

    // Anyone can create their own patient account.
    static void RegisterPatient()
    {
        List<User> users = FileHandler.LoadUsers();

        Header("CREATE PATIENT ACCOUNT");

        string username = FileHandler.Clean(Read("Choose a username: "));

        if (username.Length == 0 || username.Contains(" "))
        {
            Error("Username cannot be empty or contain spaces.");
            return;
        }

        if (users.Any(u => SameText(u.Username, username)))
        {
            Error("That username already exists.");
            return;
        }

        string password = FileHandler.Clean(ReadSecret("Choose a password (min 4 characters): "));

        if (password.Length < 4)
        {
            Error("Password must be at least 4 characters.");
            return;
        }

        string confirm = FileHandler.Clean(ReadSecret("Confirm password: "));

        if (confirm != password)
        {
            Error("The passwords do not match.");
            return;
        }

        string fullName = FileHandler.Clean(Read("Full name: "));

        if (fullName.Length == 0)
        {
            Error("Name cannot be empty.");
            return;
        }

        if (!int.TryParse(Read("Age: "), out int age) || age < 0 || age > 130)
        {
            Error("Invalid age. Please enter a number from 0 to 130.");
            return;
        }

        users.Add(new User(username, password, "Patient", "", fullName, age));
        FileHandler.SaveUsers(users);

        Success("Account created! You can now log in as " + username + ".");
    }

    static void PatientMenu(User patient)
    {
        while (true)
        {
            ClearScreen();
            LoggedInAs(patient);

            int booked = FileHandler.LoadAppointments().Count(a =>
                SameText(a.PatientUsername, patient.Username) && a.Status == "Booked");

            int choice = Menu("PATIENT MENU  (" + patient.FullName + ", " + patient.Age + ")",
                "View Hospitals",
                "View Services",
                "Hospital Finder",
                "Book Appointment",
                booked > 0 ? "My Appointments (" + booked + " booked)" : "My Appointments",
                "My Diagnosis History",
                "Send Feedback",
                "Logout");

            if (choice == 0)
            {
                GuestViewHospitals();
                BackToMenu();
            }
            else if (choice == 1)
            {
                ViewServices();
                BackToMenu();
            }
            else if (choice == 2)
                HospitalFinderMenu();           // has its own menu
            else if (choice == 3)
            {
                BookAppointment(patient);
                BackToMenu();
            }
            else if (choice == 4)
                MyAppointments(patient);        // has its own menu
            else if (choice == 5)
            {
                MyDiagnosisHistory(patient);
                BackToMenu();
            }
            else if (choice == 6)
            {
                SendFeedback(patient.FullName, "Patient");
                BackToMenu();
            }
            else
                return;
        }
    }

    static void GuestViewHospitals()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        DisplayDirectory(hospitals);

        if (hospitals.Count == 0)
            return;

        int index = Pick("Select a hospital for details", HospitalLabels(hospitals));

        if (index >= 0)
        {
            Header("HOSPITAL DETAILS");
            ShowHospitalDetails(hospitals[index]);
        }
    }

    static List<string> AllServices(List<Hospital> hospitals)
    {
        return hospitals
            .SelectMany(h => h.Specialties.Split(';'))
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Key)
            .OrderBy(s => s)
            .ToList();
    }

    static void ViewServices()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();
        List<string> services = AllServices(hospitals);

        Header("SERVICES");

        int emergencyCount = hospitals.Count(h => h.HasEmergencyServices);

        if (services.Count == 0 && emergencyCount == 0)
        {
            Warn("No services are listed yet.");
            return;
        }

        BarChart chart = NewBarChart("Hospitals offering each service");

        chart.AddItem("Emergency services", emergencyCount, Color.Red);

        for (int i = 0; i < services.Count; i++)
        {
            string service = services[i];

            int count = hospitals.Count(h => h.Specialties.Split(';')
                .Any(s => s.Trim().Equals(service, StringComparison.OrdinalIgnoreCase)));

            chart.AddItem(Plain(service), count, Palette[i % Palette.Length]);
        }

        AnsiConsole.Write(chart);

        List<string> labels = new List<string>();
        labels.Add("Emergency services");
        labels.AddRange(services);

        int index = Pick("Select a service to see which hospitals offer it", labels);

        if (index < 0)
            return;

        List<Hospital> offering;

        if (index == 0)
        {
            offering = hospitals.Where(h => h.HasEmergencyServices).ToList();
        }
        else
        {
            string chosen = services[index - 1];

            offering = hospitals
                .Where(h => h.Specialties.Split(';')
                    .Any(s => s.Trim().Equals(chosen, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        Header("HOSPITALS OFFERING: " + labels[index].ToUpper());

        if (offering.Count == 0)
        {
            Warn("No hospitals offer that service.");
            return;
        }

        Table table = NewTable("Hospital", "Location", "Status");

        foreach (Hospital h in offering)
            table.AddRow(Esc(h.Name), Esc(h.Location), StatusMarkup(h));

        AnsiConsole.Write(table);
    }

    static void HospitalFinderMenu()
    {
        while (true)
        {
            ClearScreen();

            int choice = Menu("HOSPITAL FINDER",
                "Find Nearest Hospitals",
                "Find Hospitals with Emergency Services",
                "Find Hospitals by Service",
                "Back");

            if (choice == 3)
                return;

            if (choice == 0)
            {
                FindAndDisplay(FileHandler.LoadHospitals());
            }
            else if (choice == 1)
            {
                FindAndDisplay(FileHandler.LoadHospitals()
                    .Where(h => h.HasEmergencyServices).ToList());
            }
            else if (choice == 2)
            {
                FindHospitalsByService();
            }

            BackToMenu();
        }
    }

    static void FindHospitalsByService()
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();
        List<string> services = AllServices(hospitals);

        if (services.Count == 0)
        {
            Warn("No services are listed yet.");
            return;
        }

        int index = Pick("Select the service you need", services);

        if (index < 0)
            return;

        string service = services[index];

        FindAndDisplay(hospitals
            .Where(h => h.Specialties.Split(';')
                .Any(s => s.Trim().Equals(service, StringComparison.OrdinalIgnoreCase)))
            .ToList());
    }

    static void FindAndDisplay(List<Hospital> hospitals)
    {
        if (hospitals.Count == 0)
        {
            Warn("No matching hospitals found.");
            return;
        }

        if (!GetCoordinates(out double latitude, out double longitude))
            return;

        HospitalFinder finder = new HospitalFinder(hospitals);
        List<HospitalResult> results =
            finder.FindNearestHospitals(latitude, longitude);

        int shown = Math.Min(10, results.Count);
        double max = results.Take(shown).Max(r => r.Distance);

        Header("NEAREST HOSPITALS");

        Table table = NewTable("No.", "Hospital", "Location", "Distance", "Status");

        for (int i = 0; i < shown; i++)
        {
            HospitalResult r = results[i];

            table.AddRow(
                (i + 1).ToString(),
                Esc(r.Hospital.Name),
                Esc(r.Hospital.Location),
                r.Distance.ToString("F2", CultureInfo.InvariantCulture) + " km",
                StatusMarkup(r.Hospital));
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        BarChart chart = NewBarChart("Distance from you in km (green near, red far)");

        for (int i = 0; i < shown; i++)
        {
            HospitalResult r = results[i];
            double fraction = max > 0 ? r.Distance / max : 0;

            chart.AddItem(
                (i + 1) + ". " + Plain(Fit(r.Hospital.Name, 30)),
                Math.Round(r.Distance, 2),
                LevelColor(fraction));
        }

        AnsiConsole.Write(chart);

        AnsiConsole.MarkupLine("[grey]Showing the nearest " + shown + " of " +
            results.Count + " hospital(s).[/]");
    }

    static bool GetCoordinatesManually(out double latitude, out double longitude)
    {
        string latInput = Read("Enter your latitude: ");
        string lonInput = Read("Enter your longitude: ");

        bool validLat = double.TryParse(
            latInput, NumberStyles.Float,
            CultureInfo.InvariantCulture, out latitude);

        bool validLon = double.TryParse(
            lonInput, NumberStyles.Float,
            CultureInfo.InvariantCulture, out longitude);

        if (!validLat || !validLon ||
            latitude < -90 || latitude > 90 ||
            longitude < -180 || longitude > 180)
        {
            Error("Invalid coordinates.");
            return false;
        }

        return true;
    }

    static bool GetCoordinates(out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;

        List<string> labels = Places.Select(p => p.Name).ToList();
        labels.Add("Enter coordinates manually");

        int index = Pick("Where are you?", labels);

        if (index < 0)
            return false;

        if (index == Places.Length)
            return GetCoordinatesManually(out latitude, out longitude);

        latitude = Places[index].Lat;
        longitude = Places[index].Lon;
        return true;
    }

    // ---------- Patient: booking ----------

    // Services a patient can choose from: every hospital service plus
    // every doctor's medical field.
    static List<string> BookableServices(List<Hospital> hospitals, List<User> users)
    {
        List<string> all = AllServices(hospitals);

        foreach (User u in users.Where(u => u.Role == "Doctor" && u.Specialty.Length > 0))
        {
            if (!all.Any(s => SameText(s, u.Specialty)))
                all.Add(u.Specialty);
        }

        return all.OrderBy(s => s).ToList();
    }

    // Finds every free doctor / hospital / time for a service on one date.
    // A slot is free when the doctor has a round at an available hospital
    // that day, the time has not passed, and nobody has booked it yet.
    static List<SlotOption> FindSlots(string service, DateTime date)
    {
        List<SlotOption> options = new List<SlotOption>();

        List<User> doctors = FileHandler.LoadUsers()
            .Where(u => u.Role == "Doctor" && SameText(u.Specialty, service))
            .ToList();

        List<Hospital> hospitals = FileHandler.LoadHospitals()
            .Where(h => h.IsAvailable).ToList();

        List<Schedule> schedules = FileHandler.LoadSchedules();

        string dateText = TimeHelper.DateText(date);
        string day = date.DayOfWeek.ToString();

        List<Appointment> taken = FileHandler.LoadAppointments()
            .Where(a => a.Status == "Booked" && a.Date == dateText)
            .ToList();

        int nowMinutes = date.Date == DateTime.Today
            ? (int)DateTime.Now.TimeOfDay.TotalMinutes
            : -1;

        foreach (User doctor in doctors)
        {
            foreach (Schedule s in schedules)
            {
                if (!SameText(s.DoctorUsername, doctor.Username) || !SameText(s.Day, day))
                    continue;

                Hospital hospital = hospitals.FirstOrDefault(h => h.Id == s.HospitalId);

                if (hospital == null)
                    continue;

                int start = TimeHelper.ToMinutes(s.Start);
                int end = TimeHelper.ToMinutes(s.End);

                for (int m = start; m + TimeHelper.SlotMinutes <= end; m += TimeHelper.SlotMinutes)
                {
                    if (m <= nowMinutes)
                        continue;

                    string time = TimeHelper.ToTime(m);

                    bool isTaken = taken.Any(a =>
                        SameText(a.DoctorUsername, doctor.Username) && a.Time == time);

                    if (!isTaken)
                        options.Add(new SlotOption(doctor, hospital, time));
                }
            }
        }

        return options;
    }

    static void BookAppointment(User patient)
    {
        string patientName = patient.FullName;
        int patientAge = patient.Age;

        List<User> users = FileHandler.LoadUsers();
        List<Hospital> hospitals = FileHandler.LoadHospitals();
        List<Schedule> schedules = FileHandler.LoadSchedules();

        List<string> services = BookableServices(hospitals, users);

        if (services.Count == 0)
        {
            Warn("No services are listed yet.");
            return;
        }

        Header("BOOK AN APPOINTMENT");

        // Step 1: service
        List<string> serviceLabels = new List<string>();

        foreach (string s in services)
        {
            int doctorCount = users.Count(u =>
                u.Role == "Doctor" && SameText(u.Specialty, s) &&
                schedules.Any(x => SameText(x.DoctorUsername, u.Username)));

            serviceLabels.Add(s + (doctorCount == 0
                ? "  (no doctor scheduled)"
                : "  (" + doctorCount + " doctor(s))"));
        }

        int serviceIndex = Pick("Choose the service you need", serviceLabels);

        if (serviceIndex < 0)
            return;

        string service = services[serviceIndex];

        // Step 2: date (next 7 days, with the number of open slots)
        List<DateTime> dates = new List<DateTime>();
        List<string> dateLabels = new List<string>();

        for (int i = 0; i < 7; i++)
        {
            DateTime d = DateTime.Today.AddDays(i);
            int open = FindSlots(service, d).Count;

            dates.Add(d);
            dateLabels.Add(
                d.ToString("ddd yyyy-MM-dd", CultureInfo.InvariantCulture) +
                (i == 0 ? " (today)" : "") +
                (open == 0 ? "  - no open slots" : "  - " + open + " open slot(s)"));
        }

        int dateIndex = Pick("Choose a date", dateLabels);

        if (dateIndex < 0)
            return;

        DateTime date = dates[dateIndex];
        string dateText = TimeHelper.DateText(date);

        List<SlotOption> slots = FindSlots(service, date);

        if (slots.Count == 0)
        {
            Warn("No doctor is available for " + service + " on " + dateText +
                ". Please try another date or service.");
            return;
        }

        // Step 3: time
        List<string> times = slots
            .Select(s => s.Time)
            .Distinct()
            .OrderBy(t => TimeHelper.ToMinutes(t))
            .ToList();

        List<string> timeLabels = times
            .Select(t => t + "  (" + slots.Count(s => s.Time == t) + " doctor(s) available)")
            .ToList();

        int timeIndex = Pick("Choose a time (" + TimeHelper.SlotMinutes + " minutes each)", timeLabels);

        if (timeIndex < 0)
            return;

        string time = times[timeIndex];

        // Step 4: doctor free at that time
        List<SlotOption> choices = slots.Where(s => s.Time == time).ToList();

        List<string> doctorLabels = choices
            .Select(c => "Dr. " + c.Doctor.Username + " - " + c.Doctor.Specialty +
                " - " + c.Hospital.Name + " (" + c.Hospital.Location + ")")
            .ToList();

        int doctorIndex = Pick("Choose a doctor available at " + time, doctorLabels);

        if (doctorIndex < 0)
            return;

        SlotOption chosen = choices[doctorIndex];

        // Final checks
        List<Appointment> all = FileHandler.LoadAppointments();

        bool patientBusy = all.Any(a =>
            a.Status == "Booked" &&
            SameText(a.PatientUsername, patient.Username) &&
            a.Date == dateText && a.Time == time);

        if (patientBusy)
        {
            Error("You already have an appointment on " + dateText + " at " + time + ".");
            return;
        }

        bool slotTaken = all.Any(a =>
            a.Status == "Booked" &&
            SameText(a.DoctorUsername, chosen.Doctor.Username) &&
            a.Date == dateText && a.Time == time);

        if (slotTaken)
        {
            Error("That time was just taken. Please choose another one.");
            return;
        }

        string summary =
            "[bold]Patient:[/]   " + Esc(patientName) + " (" + patientAge + ")\n" +
            "[bold]Service:[/]   " + Esc(service) + "\n" +
            "[bold]Doctor:[/]    Dr. " + Esc(chosen.Doctor.Username) + "\n" +
            "[bold]Hospital:[/]  " + Esc(chosen.Hospital.Name) + " (" + Esc(chosen.Hospital.Location) + ")\n" +
            "[bold]Date:[/]      " + dateText + " (" + date.DayOfWeek + ")\n" +
            "[bold]Time:[/]      " + time;

        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Panel(summary)
            .Header("[bold aqua] Confirm appointment [/]")
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Aqua));

        if (!AnsiConsole.Confirm("Book this appointment?", true))
        {
            Warn("Cancelled.");
            return;
        }

        int newId = all.Count == 0 ? 1 : all.Max(a => a.Id) + 1;

        all.Add(new Appointment(
            newId, chosen.Hospital.Id, chosen.Doctor.Username, service,
            dateText, time, patientName, patientAge, "Booked", patient.Username));

        FileHandler.SaveAppointments(all);

        Success("Appointment booked! Your appointment number is #" + newId + ".");
    }

    static void MyAppointments(User patient)
    {
        while (true)
        {
            ClearScreen();

            List<Appointment> all = FileHandler.LoadAppointments();
            List<Hospital> hospitals = FileHandler.LoadHospitals();

            List<Appointment> mine = all
                .Where(a => SameText(a.PatientUsername, patient.Username))
                .OrderBy(a => a.Date)
                .ThenBy(a => TimeHelper.ToMinutes(a.Time))
                .ToList();

            int booked = mine.Count(a => a.Status == "Booked");

            int choice = Menu("MY APPOINTMENTS  (" + booked + " booked)",
                "View My Appointments",
                "Cancel an Appointment",
                "Back");

            if (choice == 2)
                return;

            if (choice == 0)
            {
                Header("MY APPOINTMENTS (" + patient.FullName + ")");
                PrintAppointments(mine, hospitals, false);
            }
            else if (choice == 1)
            {
                CancelMyAppointment(all, mine);
            }

            BackToMenu();
        }
    }

    // all = every appointment (saved back to the file), mine = this patient's
    static void CancelMyAppointment(List<Appointment> all, List<Appointment> mine)
    {
        List<Appointment> cancellable = mine.Where(a => a.Status == "Booked").ToList();

        if (cancellable.Count == 0)
        {
            Warn("You have no booked appointments to cancel.");
            return;
        }

        List<string> labels = cancellable
            .Select(a => "#" + a.Id + "  " + a.Date + " " + a.Time + " - " +
                a.Service + " with Dr. " + a.DoctorUsername)
            .ToList();

        int index = Pick("Select the appointment to cancel", labels);

        if (index < 0)
            return;

        Appointment target = cancellable[index];

        Header("CANCEL APPOINTMENT");
        AnsiConsole.MarkupLine(Esc(labels[index]));

        if (!AnsiConsole.Confirm("Cancel appointment [bold]#" + target.Id + "[/]?", false))
        {
            Warn("Cancelled.");
            return;
        }

        target.Status = "Cancelled";
        FileHandler.SaveAppointments(all);

        Success("Appointment cancelled.");
    }

    // doctorView = true shows the patient columns, false shows the doctor columns.
    static void PrintAppointments(List<Appointment> list, List<Hospital> hospitals, bool doctorView)
    {
        if (list.Count == 0)
        {
            Warn("No appointments to show.");
            return;
        }

        Table table = doctorView
            ? NewTable("ID", "Date", "Time", "Patient", "Age", "Service", "Hospital", "Status")
            : NewTable("ID", "Date", "Time", "Service", "Doctor", "Hospital", "Status");

        foreach (Appointment a in list)
        {
            if (doctorView)
            {
                table.AddRow(
                    a.Id.ToString(),
                    a.Date,
                    a.Time,
                    Esc(a.PatientName),
                    a.PatientAge.ToString(),
                    Esc(a.Service),
                    Esc(HospitalName(hospitals, a.HospitalId)),
                    AppointmentStatusMarkup(a.Status));
            }
            else
            {
                table.AddRow(
                    a.Id.ToString(),
                    a.Date,
                    a.Time,
                    Esc(a.Service),
                    "Dr. " + Esc(a.DoctorUsername),
                    Esc(HospitalName(hospitals, a.HospitalId)),
                    AppointmentStatusMarkup(a.Status));
            }
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Appointments shown: " + list.Count + "[/]");
    }

    // ============================================================
    //  DOCTOR
    // ============================================================

    static bool IsMyAppointment(Appointment a, User doctor)
    {
        return SameText(a.DoctorUsername, doctor.Username);
    }

    static int CountUpcoming(User doctor)
    {
        string today = TimeHelper.DateText(DateTime.Today);

        return FileHandler.LoadAppointments().Count(a =>
            IsMyAppointment(a, doctor) && a.Status == "Booked" &&
            string.CompareOrdinal(a.Date, today) >= 0);
    }

    static void DoctorMenu(User doctor)
    {
        while (true)
        {
            ClearScreen();
            LoggedInAs(doctor);

            int upcoming = CountUpcoming(doctor);

            int choice = Menu(
                "DOCTOR MENU" + (doctor.Specialty.Length > 0 ? "  (" + doctor.Specialty + ")" : ""),
                upcoming > 0 ? "Appointments (" + upcoming + " upcoming)" : "Appointments",
                "Rounds and Schedule",
                "Patients",
                "Send Feedback",
                "Logout");

            if (choice == 0)
                DoctorAppointments(doctor);     // has its own menu
            else if (choice == 1)
                ScheduleMenu(doctor);           // has its own menu
            else if (choice == 2)
                PatientsMenu(doctor);           // has its own menu
            else if (choice == 3)
            {
                SendFeedback(doctor.Username, "Doctor");
                BackToMenu();
            }
            else
                return;
        }
    }

    // ---------- Doctor: appointments ----------

    static void DoctorAppointments(User doctor)
    {
        while (true)
        {
            ClearScreen();

            List<Appointment> all = FileHandler.LoadAppointments();
            List<Hospital> hospitals = FileHandler.LoadHospitals();
            string today = TimeHelper.DateText(DateTime.Today);

            List<Appointment> mine = all
                .Where(a => IsMyAppointment(a, doctor))
                .OrderBy(a => a.Date)
                .ThenBy(a => TimeHelper.ToMinutes(a.Time))
                .ToList();

            int choice = Menu("MY APPOINTMENTS  (" + CountUpcoming(doctor) + " upcoming)",
                "Upcoming Appointments",
                "Today's Appointments",
                "All Appointments (history)",
                "Diagnose a Patient (start appointment)",
                "Patient History",
                "Cancel an Appointment",
                "Back");

            if (choice == 6)
                return;

            if (choice == 0)
            {
                Header("UPCOMING APPOINTMENTS (" + doctor.Username + ")");

                PrintAppointments(mine.Where(a => a.Status == "Booked" &&
                    string.CompareOrdinal(a.Date, today) >= 0).ToList(), hospitals, true);
            }
            else if (choice == 1)
            {
                Header("TODAY'S APPOINTMENTS (" + today + ")");

                PrintAppointments(mine.Where(a => a.Date == today &&
                    a.Status != "Cancelled").ToList(), hospitals, true);
            }
            else if (choice == 2)
            {
                Header("ALL APPOINTMENTS (" + doctor.Username + ")");
                PrintAppointments(mine, hospitals, true);
            }
            else if (choice == 3)
            {
                DiagnosePatient(doctor);
            }
            else if (choice == 4)
            {
                DoctorPatientHistory(doctor);
            }
            else if (choice == 5)
            {
                UpdateAppointmentStatus(doctor, "Cancelled");
            }

            BackToMenu();
        }
    }

    // ---------- Diagnosis and patient history ----------

    static string Limit(string text, int max)
    {
        if (text == null)
            return "";

        return text.Length <= max ? text : text.Substring(0, max);
    }

    // A patient's records, optionally limited to some hospitals.
    // Patients without an account (no username) have no history.
    static List<Diagnosis> HistoryFor(List<Diagnosis> records,
        string patientUsername, List<int> hospitalIds)
    {
        if (string.IsNullOrWhiteSpace(patientUsername))
            return new List<Diagnosis>();

        return records
            .Where(d => SameText(d.PatientUsername, patientUsername) &&
                (hospitalIds == null || hospitalIds.Contains(d.HospitalId)))
            .ToList();
    }

    // Prints diagnosis records as panels, newest first.
    static void PrintDiagnoses(List<Diagnosis> list, List<Hospital> hospitals)
    {
        if (list.Count == 0)
        {
            Warn("No diagnosis records to show.");
            return;
        }

        AnsiConsole.WriteLine();

        foreach (Diagnosis d in list.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id))
        {
            string body =
                "[bold]Diagnosis:[/]   " + Esc(d.Findings) + "\n" +
                "[bold]Treatment:[/]   " + (d.Treatment.Length == 0 ? "[grey]-[/]" : Esc(d.Treatment)) + "\n" +
                "[bold]Notes:[/]       " + (d.Notes.Length == 0 ? "[grey]-[/]" : Esc(d.Notes));

            AnsiConsole.Write(new Panel(body)
                .Header("[bold aqua] " + Esc(d.Date) + " [/][grey]" +
                    Esc(HospitalName(hospitals, d.HospitalId)) +
                    " - Dr. " + Esc(d.DoctorUsername) + "[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Aqua));
        }

        AnsiConsole.MarkupLine("[grey]Records shown: " + list.Count + "[/]");
    }

    // The doctor sees the patient's earlier visits at the same hospital,
    // records a diagnosis, and the appointment is marked as done.
    static void DiagnosePatient(User doctor)
    {
        List<Appointment> all = FileHandler.LoadAppointments();
        List<Hospital> hospitals = FileHandler.LoadHospitals();
        string today = TimeHelper.DateText(DateTime.Today);

        List<Appointment> due = all
            .Where(a => IsMyAppointment(a, doctor) && a.Status == "Booked" &&
                string.CompareOrdinal(a.Date, today) <= 0)
            .OrderBy(a => a.Date)
            .ThenBy(a => TimeHelper.ToMinutes(a.Time))
            .ToList();

        if (due.Count == 0)
        {
            Warn("No booked appointments are due. An appointment can be diagnosed on or after its date.");
            return;
        }

        List<string> labels = due
            .Select(a => "#" + a.Id + "  " + a.Date + " " + a.Time + " - " +
                a.PatientName + " (" + a.PatientAge + ") - " + a.Service +
                " - " + HospitalName(hospitals, a.HospitalId))
            .ToList();

        int index = Pick("Select the patient to diagnose", labels);

        if (index < 0)
            return;

        Appointment appointment = due[index];
        List<Diagnosis> records = FileHandler.LoadDiagnoses();

        Header("DIAGNOSE PATIENT");

        string info =
            "[bold]Patient:[/]    " + Esc(appointment.PatientName) + " (" + appointment.PatientAge + ")\n" +
            "[bold]Service:[/]    " + Esc(appointment.Service) + "\n" +
            "[bold]Hospital:[/]   " + Esc(HospitalName(hospitals, appointment.HospitalId)) + "\n" +
            "[bold]Visit:[/]      " + appointment.Date + " " + appointment.Time;

        AnsiConsole.Write(new Panel(info)
            .Header("[bold aqua] Appointment #" + appointment.Id + " [/]")
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Aqua));

        List<Diagnosis> previous = HistoryFor(records, appointment.PatientUsername,
            new List<int> { appointment.HospitalId });

        if (previous.Count == 0)
        {
            AnsiConsole.MarkupLine("\n[grey]First visit at this hospital: no earlier records.[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("\n[yellow]This patient has " + previous.Count +
                " earlier record(s) at this hospital:[/]");
            PrintDiagnoses(previous, hospitals);
        }

        AnsiConsole.WriteLine();

        string findings = Limit(FileHandler.Clean(Read("Diagnosis: ")), 300);

        if (findings.Length == 0)
        {
            Error("A diagnosis is required. Nothing was saved.");
            return;
        }

        string treatment = Limit(FileHandler.Clean(Read("Treatment / prescription (optional): ")), 300);
        string notes = Limit(FileHandler.Clean(Read("Notes (optional): ")), 300);

        if (!AnsiConsole.Confirm("Save this diagnosis and complete the appointment?", true))
        {
            Warn("Cancelled. Nothing was saved.");
            return;
        }

        int newId = records.Count == 0 ? 1 : records.Max(r => r.Id) + 1;

        records.Add(new Diagnosis(
            newId, appointment.Id, appointment.PatientUsername, appointment.PatientName,
            doctor.Username, appointment.HospitalId, appointment.Date,
            findings, treatment, notes));

        appointment.Status = "Done";

        FileHandler.SaveDiagnoses(records);
        FileHandler.SaveAppointments(all);

        Success("Diagnosis saved. Appointment #" + appointment.Id + " is now Done.");
    }

    // The doctor picks a patient they have seen and pulls up the records
    // from the hospital(s) where they have had appointments with that patient.
    static void DoctorPatientHistory(User doctor)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        List<Appointment> mine = FileHandler.LoadAppointments()
            .Where(a => IsMyAppointment(a, doctor) &&
                !string.IsNullOrWhiteSpace(a.PatientUsername))
            .ToList();

        var groups = mine
            .GroupBy(a => a.PatientUsername.ToLowerInvariant())
            .OrderBy(g => g.First().PatientName)
            .ToList();

        if (groups.Count == 0)
        {
            Warn("You have no patients with an account yet.");
            return;
        }

        List<string> labels = groups
            .Select(g => g.First().PatientName + " (" + g.First().PatientAge + ") - " +
                g.Count(a => a.Status == "Done") + " completed visit(s) with you, " +
                g.Count(a => a.Status == "Booked") + " booked")
            .ToList();

        int index = Pick("Select a patient to pull up their history", labels);

        if (index < 0)
            return;

        var group = groups[index];

        List<int> hospitalIds = group.Select(a => a.HospitalId).Distinct().ToList();
        List<Diagnosis> history = HistoryFor(FileHandler.LoadDiagnoses(), group.Key, hospitalIds);

        Header("HISTORY: " + group.First().PatientName.ToUpper());

        AnsiConsole.MarkupLine("[grey]Records from the hospital(s) where you have seen this patient: " +
            Esc(string.Join(", ", hospitalIds.Select(id => HospitalName(hospitals, id)))) + "[/]");

        PrintDiagnoses(history, hospitals);
    }

    // The patient's own diagnosis history, optionally for one hospital.
    static void MyDiagnosisHistory(User patient)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        List<Diagnosis> mine = HistoryFor(FileHandler.LoadDiagnoses(), patient.Username, null);

        Header("MY DIAGNOSIS HISTORY (" + patient.FullName + ")");

        if (mine.Count == 0)
        {
            Warn("You have no diagnosis records yet. They appear here after a doctor completes your appointment.");
            return;
        }

        List<int> hospitalIds = mine.Select(d => d.HospitalId).Distinct().ToList();

        List<string> labels = new List<string>();
        labels.Add("All hospitals (" + mine.Count + " record(s))");

        foreach (int id in hospitalIds)
        {
            labels.Add(HospitalName(hospitals, id) + " (" +
                mine.Count(d => d.HospitalId == id) + " record(s))");
        }

        int index = Pick("Show the records from which hospital?", labels);

        if (index < 0)
            return;

        List<Diagnosis> shown = index == 0
            ? mine
            : mine.Where(d => d.HospitalId == hospitalIds[index - 1]).ToList();

        Header("DIAGNOSIS HISTORY: " + labels[index].ToUpper());
        PrintDiagnoses(shown, hospitals);
    }

    // Marks one of the doctor's booked appointments as Done or Cancelled.
    // Only appointments that are today or earlier can be marked as done.
    static void UpdateAppointmentStatus(User doctor, string newStatus)
    {
        List<Appointment> all = FileHandler.LoadAppointments();
        string today = TimeHelper.DateText(DateTime.Today);

        List<Appointment> candidates = all
            .Where(a => IsMyAppointment(a, doctor) && a.Status == "Booked" &&
                (newStatus != "Done" || string.CompareOrdinal(a.Date, today) <= 0))
            .OrderBy(a => a.Date)
            .ThenBy(a => TimeHelper.ToMinutes(a.Time))
            .ToList();

        if (candidates.Count == 0)
        {
            Warn(newStatus == "Done"
                ? "No appointments are due to be marked as done."
                : "You have no booked appointments to cancel.");
            return;
        }

        List<string> labels = candidates
            .Select(a => "#" + a.Id + "  " + a.Date + " " + a.Time + " - " +
                a.PatientName + " (" + a.PatientAge + ") - " + a.Service)
            .ToList();

        int index = Pick(newStatus == "Done"
            ? "Select the appointment to mark as done"
            : "Select the appointment to cancel", labels);

        if (index < 0)
            return;

        Appointment target = candidates[index];

        Header(newStatus == "Done" ? "MARK APPOINTMENT AS DONE" : "CANCEL APPOINTMENT");
        AnsiConsole.MarkupLine(Esc(labels[index]));

        string question = (newStatus == "Done" ? "Mark" : "Cancel") +
            " appointment [bold]#" + target.Id + "[/] with [bold]" +
            Esc(target.PatientName) + "[/]" + (newStatus == "Done" ? " as done?" : "?");

        if (!AnsiConsole.Confirm(question, false))
        {
            Warn("Cancelled.");
            return;
        }

        target.Status = newStatus;
        FileHandler.SaveAppointments(all);

        Success("Appointment #" + target.Id + " is now " + newStatus + ".");
    }

    // ---------- Doctor: rounds and schedule ----------

    static void ScheduleMenu(User doctor)
    {
        while (true)
        {
            ClearScreen();

            int choice = Menu("ROUNDS AND SCHEDULE",
                "View Hospitals Available for Rounds",
                "View My Schedule",
                "Add a Time Slot",
                "Remove a Time Slot",
                "Back");

            if (choice == 4)
                return;

            if (choice == 0)
                ShowRounds(doctor);
            else if (choice == 1)
                ViewSchedule(doctor);
            else if (choice == 2)
                AddTimeSlot(doctor);
            else if (choice == 3)
                RemoveTimeSlot(doctor);

            BackToMenu();
        }
    }

    static void ShowRounds(User doctor)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals()
            .Where(h => h.IsAvailable).ToList();
        List<Patient> patients = FileHandler.LoadPatients();
        List<Schedule> schedules = FileHandler.LoadSchedules();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals are currently available.");
            return;
        }

        List<HospitalResult> rows;
        bool sorted = false;

        bool wantsSort = AnsiConsole.Confirm("Sort by distance from your location?", true);

        if (wantsSort && GetCoordinates(out double latitude, out double longitude))
        {
            rows = new HospitalFinder(hospitals).FindNearestHospitals(latitude, longitude);
            sorted = true;
        }
        else
        {
            rows = hospitals
                .OrderBy(h => h.Name)
                .Select(h => new HospitalResult(h, -1))
                .ToList();
        }

        Header("HOSPITALS AVAILABLE FOR ROUNDS");

        Table table = sorted
            ? NewTable("No.", "Hospital", "Location", "Patients", "Occupancy", "My slots", "Distance")
            : NewTable("No.", "Hospital", "Location", "Patients", "Occupancy", "My slots");

        for (int i = 0; i < rows.Count; i++)
        {
            Hospital h = rows[i].Hospital;
            int count = CountPatients(patients, h.Id);
            int mySlots = schedules.Count(s =>
                s.HospitalId == h.Id && SameText(s.DoctorUsername, doctor.Username));

            List<string> cells = new List<string>();
            cells.Add((i + 1).ToString());
            cells.Add(Esc(h.Name));
            cells.Add(Esc(h.Location));
            cells.Add(count + "/" + h.Beds);
            cells.Add(OccupancyMarkup(count, h.Beds));
            cells.Add(mySlots == 0 ? "[grey]0[/]" : "[green]" + mySlots + "[/]");

            if (sorted)
                cells.Add(rows[i].Distance.ToString("F2", CultureInfo.InvariantCulture) + " km");

            table.AddRow(cells.ToArray());
        }

        AnsiConsole.Write(table);

        AnsiConsole.MarkupLine("[grey]" + rows.Count + " available hospital(s). " +
            (sorted ? "Listed from nearest to farthest." : "Listed alphabetically.") + "[/]");
    }

    static List<Schedule> MySchedule(User doctor)
    {
        return FileHandler.LoadSchedules()
            .Where(s => SameText(s.DoctorUsername, doctor.Username))
            .OrderBy(s => DayIndex(s.Day))
            .ThenBy(s => TimeHelper.ToMinutes(s.Start))
            .ToList();
    }

    static void ViewSchedule(User doctor)
    {
        List<Schedule> mine = MySchedule(doctor);
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        Header("MY SCHEDULE (" + doctor.Username + ")");

        if (mine.Count == 0)
        {
            Warn("You have no time slots yet. Use Add a Time Slot so patients can book you.");
            return;
        }

        Table table = NewTable("No.", "Day", "Time", "Hospital", "Location", "Hospital status");

        for (int i = 0; i < mine.Count; i++)
        {
            Schedule s = mine[i];
            Hospital h = hospitals.FirstOrDefault(x => x.Id == s.HospitalId);

            table.AddRow(
                (i + 1).ToString(),
                Esc(s.Day),
                s.Start + " - " + s.End,
                Esc(h == null ? "(deleted)" : h.Name),
                Esc(h == null ? "-" : h.Location),
                h == null ? "[grey]-[/]" : StatusMarkup(h));
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Patients can book you in " + TimeHelper.SlotMinutes +
            "-minute appointments inside these time slots.[/]");
    }

    static void AddTimeSlot(User doctor)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals()
            .Where(h => h.IsAvailable).ToList();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals are currently available.");
            return;
        }

        if (doctor.Specialty.Length == 0)
        {
            Error("Your account has no medical field, so patients cannot book you. Ask the admin to set one.");
            return;
        }

        Header("ADD A TIME SLOT");

        int hospitalIndex = Pick("Select the hospital for your round", HospitalLabels(hospitals));

        if (hospitalIndex < 0)
            return;

        Hospital hospital = hospitals[hospitalIndex];

        int dayIndex = Pick("Select the day of the week", Days.ToList());

        if (dayIndex < 0)
            return;

        string day = Days[dayIndex];

        // Times from 06:00 to 21:00 in 30-minute steps.
        List<string> times = new List<string>();

        for (int m = 6 * 60; m <= 21 * 60; m += TimeHelper.SlotMinutes)
            times.Add(TimeHelper.ToTime(m));

        List<string> startTimes = times.Take(times.Count - 1).ToList();

        int startIndex = Pick("Select your start time", startTimes);

        if (startIndex < 0)
            return;

        string start = startTimes[startIndex];
        int startMinutes = TimeHelper.ToMinutes(start);

        List<string> endTimes = times
            .Where(t => TimeHelper.ToMinutes(t) >= startMinutes + TimeHelper.SlotMinutes)
            .ToList();

        int endIndex = Pick("Select your end time", endTimes);

        if (endIndex < 0)
            return;

        string end = endTimes[endIndex];
        int endMinutes = TimeHelper.ToMinutes(end);

        List<Schedule> all = FileHandler.LoadSchedules();

        // A doctor cannot be in two places at once.
        Schedule clash = all.FirstOrDefault(s =>
            SameText(s.DoctorUsername, doctor.Username) &&
            SameText(s.Day, day) &&
            startMinutes < TimeHelper.ToMinutes(s.End) &&
            TimeHelper.ToMinutes(s.Start) < endMinutes);

        if (clash != null)
        {
            Error("That overlaps your " + clash.Day + " slot " + clash.Start + " - " + clash.End + ".");
            return;
        }

        int newId = all.Count == 0 ? 1 : all.Max(s => s.Id) + 1;

        all.Add(new Schedule(newId, doctor.Username, hospital.Id, day, start, end));
        FileHandler.SaveSchedules(all);

        Success("Added: " + day + " " + start + " - " + end + " at " + hospital.Name + ".");
    }

    // Booked appointments that fall inside one of the doctor's time slots.
    static List<Appointment> AppointmentsInSlot(List<Appointment> appointments, Schedule slot)
    {
        List<Appointment> result = new List<Appointment>();

        string today = TimeHelper.DateText(DateTime.Today);
        int start = TimeHelper.ToMinutes(slot.Start);
        int end = TimeHelper.ToMinutes(slot.End);

        foreach (Appointment a in appointments)
        {
            if (a.Status != "Booked" ||
                !SameText(a.DoctorUsername, slot.DoctorUsername) ||
                a.HospitalId != slot.HospitalId ||
                string.CompareOrdinal(a.Date, today) < 0)
                continue;

            if (!TimeHelper.TryParseDate(a.Date, out DateTime date))
                continue;

            int time = TimeHelper.ToMinutes(a.Time);

            if (date.DayOfWeek.ToString() == slot.Day && time >= start && time < end)
                result.Add(a);
        }

        return result;
    }

    static void RemoveTimeSlot(User doctor)
    {
        List<Schedule> all = FileHandler.LoadSchedules();
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        List<Schedule> mine = all
            .Where(s => SameText(s.DoctorUsername, doctor.Username))
            .OrderBy(s => DayIndex(s.Day))
            .ThenBy(s => TimeHelper.ToMinutes(s.Start))
            .ToList();

        if (mine.Count == 0)
        {
            Warn("You have no time slots to remove.");
            return;
        }

        List<string> labels = mine
            .Select(s => s.Day + " " + s.Start + " - " + s.End + "  at " +
                HospitalName(hospitals, s.HospitalId))
            .ToList();

        int index = Pick("Select the time slot to remove", labels);

        if (index < 0)
            return;

        Schedule target = mine[index];

        List<Appointment> appointments = FileHandler.LoadAppointments();
        List<Appointment> affected = AppointmentsInSlot(appointments, target);

        Header("REMOVE TIME SLOT");
        AnsiConsole.MarkupLine(Esc(labels[index]));

        if (affected.Count > 0)
        {
            AnsiConsole.MarkupLine("\n[yellow]" + affected.Count +
                " booked appointment(s) fall inside this slot and will be cancelled.[/]");
        }

        if (!AnsiConsole.Confirm("Remove this time slot?", false))
        {
            Warn("Cancelled.");
            return;
        }

        foreach (Appointment a in affected)
            a.Status = "Cancelled";

        all.Remove(target);

        FileHandler.SaveSchedules(all);
        FileHandler.SaveAppointments(appointments);

        Success("Time slot removed.");
    }

    // ---------- Doctor: patients ----------

    static void PatientsMenu(User doctor)
    {
        while (true)
        {
            ClearScreen();

            int choice = Menu("PATIENTS",
                "My Patients",
                "Find Patients in My Field (take charge)",
                "View Hospital Patients",
                "Admit Patient",
                "Discharge Patient",
                "Back");

            if (choice == 5)
                return;

            if (choice == 0)
            {
                MyPatients(doctor);     // has its own menu
                continue;
            }

            if (choice == 1)
                FindPatientsInMyField(doctor);
            else if (choice == 2)
                ViewPatientsByHospital(true);
            else if (choice == 3)
                AdmitPatient(doctor);
            else if (choice == 4)
                DischargePatient(doctor);

            BackToMenu();
        }
    }

    // Doctors view the patients of the available hospitals.
    static void ViewPatientsByHospital(bool availableOnly)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        if (availableOnly)
            hospitals = hospitals.Where(h => h.IsAvailable).ToList();

        List<Patient> patients = FileHandler.LoadPatients();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals to show.");
            return;
        }

        List<string> labels = hospitals
            .Select(h => h.Name + " - " + CountPatients(patients, h.Id) + " patient(s)")
            .ToList();

        int index = Pick("Select a hospital", labels);

        if (index < 0)
            return;

        Hospital selected = hospitals[index];

        DisplayPatients(selected,
            patients.Where(p => p.HospitalId == selected.Id).ToList());
    }

    static void DisplayPatients(Hospital h, List<Patient> list)
    {
        Header("PATIENTS AT " + h.Name.ToUpper());

        AnsiConsole.MarkupLine("Occupancy: " + OccupancyMarkup(list.Count, h.Beds) +
            "  [grey](" + list.Count + "/" + h.Beds + " beds)[/]");

        if (list.Count == 0)
        {
            Warn("No patients are admitted here.");
            return;
        }

        Table table = NewTable("ID", "Name", "Age", "Condition", "Field", "Room", "Doctor in charge");

        foreach (Patient p in list)
        {
            table.AddRow(
                p.Id.ToString(),
                Esc(p.Name),
                p.Age.ToString(),
                Esc(p.Condition),
                p.Field.Length == 0 ? "[grey]-[/]" : Esc(p.Field),
                Esc(p.Room),
                p.AttendingDoctor.Length == 0 ? "[yellow]Unassigned[/]" : Esc(p.AttendingDoctor));
        }

        AnsiConsole.Write(table);
    }

    static bool IsMine(Patient p, User doctor)
    {
        return string.Equals(p.AttendingDoctor, doctor.Username,
            StringComparison.OrdinalIgnoreCase);
    }

    // The doctor's medical field. Asks for it if the account has none.
    static string GetDoctorField(User doctor)
    {
        if (!string.IsNullOrWhiteSpace(doctor.Specialty))
            return doctor.Specialty;

        return FileHandler.Clean(Read("Your medical field (for example Cardiology): "));
    }

    // Patients the doctor is in charge of, across all hospitals.
    static void MyPatients(User doctor)
    {
        while (true)
        {
            ClearScreen();

            List<Patient> mine = FileHandler.LoadPatients()
                .Where(p => IsMine(p, doctor)).ToList();
            List<Hospital> hospitals = FileHandler.LoadHospitals();

            int choice = Menu("MY PATIENTS (" + mine.Count + " in your charge)",
                "View All My Patients",
                "Search My Patients by Name",
                "Back");

            if (choice == 2)
                return;

            if (choice == 0)
            {
                Header("MY PATIENTS (" + doctor.Username + ")");
                PrintMyPatientsTable(mine, hospitals);
            }
            else if (choice == 1)
            {
                SearchMyPatients(mine, hospitals);
            }

            BackToMenu();
        }
    }

    static void SearchMyPatients(List<Patient> mine, List<Hospital> hospitals)
    {
        Header("SEARCH MY PATIENTS");

        if (mine.Count == 0)
        {
            Warn("You have no patients in your charge. Use Find Patients in My Field to take charge of one.");
            return;
        }

        string search = Read("Enter patient name (or part of it): ");

        if (search.Length == 0)
        {
            Warn("Please type a name to search.");
            return;
        }

        List<Patient> matches = mine
            .Where(p => p.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        Header("SEARCH RESULTS FOR \"" + search + "\"");

        if (matches.Count == 0)
        {
            Warn("None of your patients match that name.");
            return;
        }

        PrintMyPatientsTable(matches, hospitals);
    }

    static void PrintMyPatientsTable(List<Patient> list, List<Hospital> hospitals)
    {
        if (list.Count == 0)
        {
            Warn("You have no patients in your charge. Use Find Patients in My Field to take charge of one.");
            return;
        }

        Table table = NewTable("ID", "Patient", "Age", "Condition", "Field", "Hospital", "Room", "Admitted");

        foreach (Patient p in list)
        {
            table.AddRow(
                p.Id.ToString(),
                Esc(p.Name),
                p.Age.ToString(),
                Esc(p.Condition),
                p.Field.Length == 0 ? "[grey]-[/]" : Esc(p.Field),
                Esc(HospitalName(hospitals, p.HospitalId)),
                Esc(p.Room),
                Esc(p.DateAdmitted));
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Patients shown: " + list.Count + "[/]");
    }

    // Lists patients in the doctor's medical field and lets the doctor take charge.
    static void FindPatientsInMyField(User doctor)
    {
        string field = GetDoctorField(doctor);

        if (field.Length == 0)
        {
            Error("A medical field is required.");
            return;
        }

        List<Hospital> hospitals = FileHandler.LoadHospitals();
        List<Patient> patients = FileHandler.LoadPatients();

        List<Patient> candidates = patients
            .Where(p => string.Equals(p.Field, field, StringComparison.OrdinalIgnoreCase)
                        && !IsMine(p, doctor))
            .ToList();

        Header("PATIENTS IN " + field.ToUpper());

        if (candidates.Count == 0)
        {
            Warn("There are no other patients in your field right now.");
            return;
        }

        Table table = NewTable("No.", "Patient", "Age", "Condition", "Hospital", "In charge");

        for (int i = 0; i < candidates.Count; i++)
        {
            Patient p = candidates[i];

            table.AddRow(
                (i + 1).ToString(),
                Esc(p.Name),
                p.Age.ToString(),
                Esc(p.Condition),
                Esc(HospitalName(hospitals, p.HospitalId)),
                p.AttendingDoctor.Length == 0 ? "[yellow]Unassigned[/]" : Esc(p.AttendingDoctor));
        }

        AnsiConsole.Write(table);

        List<string> labels = candidates
            .Select(p => p.Name + " (" + p.Condition + ") - " +
                (p.AttendingDoctor.Length == 0 ? "unassigned" : "Dr. " + p.AttendingDoctor))
            .ToList();

        int index = Pick("Select a patient to take charge of", labels);

        if (index < 0)
            return;

        Patient target = candidates[index];

        string question = "Take charge of [bold]" + Esc(target.Name) + "[/]" +
            (target.AttendingDoctor.Length == 0
                ? "?"
                : " from Dr. " + Esc(target.AttendingDoctor) + "?");

        if (!AnsiConsole.Confirm(question, false))
        {
            Warn("Cancelled.");
            return;
        }

        target.AttendingDoctor = doctor.Username;
        FileHandler.SavePatients(patients);

        Success("You are now in charge of " + target.Name + ".");
    }

    static void AdmitPatient(User doctor)
    {
        List<Hospital> hospitals = FileHandler.LoadHospitals()
            .Where(h => h.IsAvailable).ToList();
        List<Patient> patients = FileHandler.LoadPatients();

        if (hospitals.Count == 0)
        {
            Warn("No hospitals are currently available.");
            return;
        }

        string field = GetDoctorField(doctor);

        if (field.Length == 0)
        {
            Error("A medical field is required.");
            return;
        }

        List<string> labels = hospitals
            .Select(h => h.Name + " (" + CountPatients(patients, h.Id) + "/" + h.Beds + " beds)")
            .ToList();

        int index = Pick("Select the hospital to admit the patient to", labels);

        if (index < 0)
            return;

        Hospital selected = hospitals[index];

        if (CountPatients(patients, selected.Id) >= selected.Beds)
        {
            Error("This hospital has no free beds.");
            return;
        }

        Header("ADMIT PATIENT");

        string name = FileHandler.Clean(Read("Patient name: "));
        string condition = FileHandler.Clean(Read("Condition / diagnosis: "));
        string room = FileHandler.Clean(Read("Room: "));

        if (!int.TryParse(Read("Age: "), out int age) || age < 0 || age > 130)
        {
            Error("Invalid age.");
            return;
        }

        if (name.Length == 0 || condition.Length == 0 || room.Length == 0)
        {
            Error("Name, condition and room are required.");
            return;
        }

        if (!AnsiConsole.Confirm(
            "Admit [bold]" + Esc(name) + "[/] to " + Esc(selected.Name) +
            " under Dr. " + Esc(doctor.Username) + " (" + Esc(field) + ")?", true))
        {
            Warn("Cancelled.");
            return;
        }

        int newId = patients.Count == 0 ? 1 : patients.Max(p => p.Id) + 1;
        string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        patients.Add(new Patient(
            newId, selected.Id, name, age, condition, room, today,
            doctor.Username, field));

        FileHandler.SavePatients(patients);

        Success(name + " has been admitted and is in your charge.");
    }

    // A doctor can only discharge the patients in their own charge.
    static void DischargePatient(User doctor)
    {
        List<Patient> patients = FileHandler.LoadPatients();
        List<Hospital> hospitals = FileHandler.LoadHospitals();

        List<Patient> mine = patients.Where(p => IsMine(p, doctor)).ToList();

        if (mine.Count == 0)
        {
            Warn("You have no patients in your charge to discharge. Take charge of a patient first.");
            return;
        }

        List<string> labels = mine
            .Select(p => p.Name + " (" + p.Condition + ") - " + HospitalName(hospitals, p.HospitalId))
            .ToList();

        int index = Pick("Select the patient to discharge", labels);

        if (index < 0)
            return;

        Patient target = mine[index];

        Header("DISCHARGE PATIENT");
        AnsiConsole.MarkupLine(Esc(labels[index]));

        if (!AnsiConsole.Confirm("Discharge [bold]" + Esc(target.Name) + "[/]?", false))
        {
            Warn("Cancelled.");
            return;
        }

        patients.Remove(target);
        FileHandler.SavePatients(patients);

        Success(target.Name + " has been discharged.");
    }

    // ============================================================
    //  SHARED
    // ============================================================

    static void SendFeedback(string sender, string role)
    {
        Header("SEND FEEDBACK");

        string message = FileHandler.Clean(Read("Your feedback (max 300 characters): "));

        if (message.Length == 0)
        {
            Error("Feedback cannot be empty.");
            return;
        }

        if (message.Length > 300)
            message = message.Substring(0, 300);

        List<Feedback> all = FileHandler.LoadFeedback();
        int newId = all.Count == 0 ? 1 : all.Max(f => f.Id) + 1;
        string date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        all.Add(new Feedback(newId, date, sender, role, message, false));
        FileHandler.SaveFeedback(all);

        Success("Thank you! Your feedback was sent to the admin.");
    }

    static void DisplayDirectory(List<Hospital> hospitals)
    {
        Header("HOSPITAL DIRECTORY");

        if (hospitals.Count == 0)
        {
            Warn("No hospital records available.");
            return;
        }

        Table table = NewTable("ID", "Hospital", "Location", "Contact", "Status", "ER");

        foreach (Hospital h in hospitals)
        {
            table.AddRow(
                h.Id.ToString(),
                Esc(h.Name),
                Esc(h.Location),
                Esc(h.Contact),
                StatusMarkup(h),
                YesNoMarkup(h.HasEmergencyServices));
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Total hospitals: " + hospitals.Count + "[/]");
    }

    static void ShowHospitalDetails(Hospital h)
    {
        string details =
            "[bold]Location:[/]      " + Esc(h.Location) + "\n" +
            "[bold]Contact:[/]       " + Esc(h.Contact) + "\n" +
            "[bold]Specialties:[/]   " + Esc(h.Specialties) + "\n" +
            "[bold]Emergency:[/]     " + YesNoMarkup(h.HasEmergencyServices) + "\n" +
            "[bold]Status:[/]        " + StatusMarkup(h);

        AnsiConsole.Write(new Panel(details)
            .Header("[bold aqua] " + Esc(h.Name) + " [/]")
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Aqua));
    }
}