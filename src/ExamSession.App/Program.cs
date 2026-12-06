using System.Text;
using ExamSession.Domain.Commands;
using ExamSession.Domain.Common;
using ExamSession.Domain.Operations;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;
using ExamSession.Domain.Workflows;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("=== Value objects ===");
Check("CourseCode", CourseCode.Create, e => e.ToMessage(), valid: ["PSSC", "BD", "MATH1"], invalid: ["pssc", "P", "ABCDE", "PSSC\n", "", null]);
Check("ExamDate", ExamDate.Parse, e => e.ToMessage(), valid: ["2027-01-25 08:00", "2027-02-01 20:00"], invalid: ["25.01.2027", "2027-02-30 09:00", "2027-01-25 07:59", "2027-01-25 20:01", null]);
Check("Duration", Duration.Parse, e => e.ToMessage(), valid: ["30", "120", "240"], invalid: ["29", "241", "2h", "", null]);
Check("Capacity", Capacity.Parse, e => e.ToMessage(), valid: ["1", "120"], invalid: ["0", "-5", "12.5", "abc", null]);
Check("RoomNumber", RoomNumber.Create, e => e.ToMessage(), valid: ["A101", "B012"], invalid: ["a101", "A1", "101", "", null]);

Console.WriteLine();
Console.WriteLine("=== Stările ExamScheduling ===");

// Built by hand for now; in the workflow, operations produce each state from the previous one.
CourseCode course = Sample(CourseCode.Create("PSSC"));
ExamDate date = Sample(ExamDate.Parse("2027-01-25 09:00"));
ExamDate[] dates = [date, Sample(ExamDate.Parse("2027-01-27 09:00")), Sample(ExamDate.Parse("2027-01-29 12:00"))];
Duration duration = Sample(Duration.Parse("120"));
Capacity students = Sample(Capacity.Parse("90"));
RoomNumber room = Sample(RoomNumber.Create("A101"));
Capacity seats = Sample(Capacity.Parse("100"));

ExamScheduling[] states =
[
    new ExamScheduling.Unvalidated("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90"),
    new ExamScheduling.Validated(course, dates, duration, students),
    new ExamScheduling.RoomAllocated(course, date, duration, students, room, seats),
    new ExamScheduling.Published(course, date, duration, students, room, seats, new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.FromHours(2))),
];

foreach (ExamScheduling state in states)
{
    Console.WriteLine(state.Match(
        unvalidated: e => $"Unvalidated   : {e.CourseCode}, date brute: {e.ProposedDate1} | {e.ProposedDate2} | {e.ProposedDate3}",
        validated: e => $"Validated     : {e.CourseCode}, {e.ProposedDates.Count} date propuse, {e.Duration}, {e.ExpectedStudents} studenți",
        roomAllocated: e => $"RoomAllocated : {e.CourseCode}, {e.SelectedDate}, sala {e.Room} ({e.RoomCapacity} locuri)",
        published: e => $"Published     : {e.CourseCode}, {e.SelectedDate}, sala {e.Room}, publicat la {e.PublishedAt:yyyy-MM-dd HH:mm}"));
}

Console.WriteLine();
Console.WriteLine("=== Validarea propunerii (Sarcina 3.1) ===");

// BD is in the catalog but has no end date yet. PSSC ends on 2027-01-17, so its first allowed day is 2027-01-24.
// MATH ended long ago, so only the "not in the past" rule limits its dates.
DateTimeOffset now = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));
CourseCode math = Sample(CourseCode.Create("MATH"));
HashSet<CourseCode> existingCourses = [course, math, Sample(CourseCode.Create("BD"))];
Dictionary<CourseCode, DateTimeOffset> courseEndDates = new()
{
    [course] = new DateTimeOffset(2027, 1, 17, 0, 0, 0, TimeSpan.FromHours(2)),
    [math] = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(2)),
};

(string Title, ExamScheduling.Unvalidated Exam)[] proposals =
[
    ("Totul valid", new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Limită: exact 7 zile după curs (valid)", new("PSSC", "2027-01-24 08:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Limită: 6 zile după curs (1 eroare)", new("PSSC", "2027-01-23 20:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Toate câmpurile greșite (6 erori)", new("pssc", "mâine", "2027-02-30 09:00", "2027-01-29 07:00", "2h", "0")),
    ("Curs inexistent și durată greșită (2 erori)", new("POO2", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "500", "90")),
    ("Curs fără dată de încheiere (1 eroare)", new("BD", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Aceeași dată de 3 ori (2 erori)", new("PSSC", "2027-01-25 09:00", "2027-01-25 09:00", "2027-01-25 09:00", "120", "90")),
    ("Limită: acum e 18 ian 12:00; 12:00 respins, 12:01 acceptat (1 eroare)", new("MATH", "2027-01-18 12:00", "2027-01-18 12:01", "2027-01-29 12:00", "120", "90")),
];

foreach ((string title, ExamScheduling.Unvalidated exam) in proposals)
{
    Console.WriteLine($"-- {title}");
    Console.WriteLine(exam.Validate(existingCourses, courseEndDates, now).Match(
        validated => $"  ✅ {validated.CourseCode}: {string.Join(" | ", validated.ProposedDates)}, {validated.Duration}, {validated.ExpectedStudents} studenți",
        errors => string.Join(Environment.NewLine, errors.Select(error => $"  ❌ {error.ToMessage()}"))));
}

Console.WriteLine();
Console.WriteLine("=== Alocarea sălii și publicarea (Sarcina 3.2) ===");

// 90 students, 120 minutes, proposed for 25 Jan 09:00, 27 Jan 09:00 and 29 Jan 12:00.
ExamScheduling.Validated toAllocate = new(course, dates, duration, students);

(string Title, ExamHall[] Halls)[] hallSets =
[
    ("Cea mai mică sală potrivită (25 ian, A101)", [Hall("B200", 200), Hall("A101", 100), Hall("C050", 50)]),
    ("Limită: exact 90 de locuri (25 ian, A090)", [Hall("A090", 90), Hall("A089", 89)]),
    ("A101 ocupată: aceeași dată, altă sală (25 ian, B200)", [Hall("A101", 100, ("2027-01-25 10:00", 120)), Hall("B200", 200)]),
    ("Singura sală e ocupată: a doua dată (27 ian, A101)", [Hall("A101", 100, ("2027-01-25 10:59", 60))]),
    ("Limită: examene lipite, 08-09 și 11-12 (25 ian, A101)", [Hall("A101", 100, ("2027-01-25 08:00", 60), ("2027-01-25 11:00", 60))]),
    ("Ocupată la toate datele (eroare)", [Hall("A101", 100, ("2027-01-25 09:00", 120), ("2027-01-27 08:00", 240), ("2027-01-29 13:00", 30)), Hall("C050", 50)]),
    ("Săli prea mici (eroare)", [Hall("C050", 50), Hall("A089", 89)]),
];

foreach ((string title, ExamHall[] halls) in hallSets)
{
    Console.WriteLine($"-- {title}");
    Console.WriteLine(toAllocate.AllocateRoom(halls).Map(allocated => allocated.Publish(now)).Match(
        published => $"  ✅ {published.CourseCode}: {published.SelectedDate}, sala {published.Room} ({published.RoomCapacity} locuri), publicat la {published.PublishedAt:yyyy-MM-dd HH:mm}",
        error => $"  ❌ {error.ToMessage()}"));
}

Console.WriteLine();
Console.WriteLine("=== Workflow-ul complet (Sarcinile 3.3 și 3.4) ===");

ExamHall[] facultyHalls = [Hall("A101", 100, ("2027-01-25 09:00", 120)), Hall("C050", 50)];

(string Title, ScheduleExamCommand Command)[] commands =
[
    ("Valid, prima dată liberă (25 ian, C050)", new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "40")),
    ("Valid, prima dată ocupată (27 ian, A101)", new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Invalid la validare, fără alocare (2 erori)", new("pssc", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "2h", "500")),
    ("Valid, dar prea mulți studenți (1 eroare)", new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "500")),
];

foreach ((string title, ScheduleExamCommand command) in commands)
{
    Console.WriteLine($"-- {title}");
    Console.WriteLine(ScheduleExamWorkflow.Publish(command, existingCourses, courseEndDates, facultyHalls, now).Match(
        scheduled => $"  ✅ {scheduled.CourseCode}: {scheduled.StartsAt:yyyy-MM-dd HH:mm}, {scheduled.DurationMinutes} min, sala {scheduled.Room} ({scheduled.RoomCapacity} locuri)",
        error => string.Join(Environment.NewLine, error.ToMessages().Select(message => $"  ❌ {message}"))));
}

static ExamHall Hall(string number, int seats, params (string Start, int Minutes)[] bookings) =>
    new(Sample(RoomNumber.Create(number)), Sample(Capacity.Create(seats)),
        [.. bookings.Select(b => new HallBooking(Sample(ExamDate.Parse(b.Start)), Sample(Duration.Create(b.Minutes))))]);

static void Check<T, TError>(
    string name, Func<string?, Result<T, TError>> create, Func<TError, string> toMessage, string?[] valid, string?[] invalid)
{
    Console.WriteLine($"-- {name}");
    foreach (string? raw in valid)
    {
        Console.WriteLine(create(raw).Match(value => $"  ✅ Valid: {value}", error => $"  ❌ NEAȘTEPTAT: {toMessage(error)}"));
    }

    foreach (string? raw in invalid)
    {
        Console.WriteLine(create(raw).Match(value => $"  ❌ NEAȘTEPTAT: {value}", error => $"  ✅ Respins corect: {toMessage(error)}"));
    }
}

// Only for the hard-coded samples above, where an error would be a bug in this file.
static T Sample<T, TError>(Result<T, TError> result) =>
    result.Match(value => value, error => throw new InvalidOperationException($"Exemplu invalid: {error}"));
