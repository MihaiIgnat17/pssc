// Create a top-level-statements console application demonstrating ScheduleExamWorkflow
//
// Steps:
// 1. Display application title and description
// 2. Create 5 sample commands: 2 valid, 1 edge case, 1 with validation errors, 1 without a suitable room
// 3. Create mock dependencies as hardcoded in-memory values: courses, course end dates, halls, the clock
// 4. For each command: display the input, call ScheduleExamWorkflow.Publish, display the event or the error messages

using System.Text;
using ExamSession.App;
using ExamSession.Domain.Commands;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;
using ExamSession.Domain.Workflows;
using static ExamSession.App.SampleData;

Console.OutputEncoding = Encoding.UTF8;

if (args is ["checks"])
{
    ManualChecks.Run();
    return;
}

string divider = new('─', 70);

// A fixed clock keeps the demo output the same on every run.
DateTimeOffset now = new(2027, 1, 18, 12, 0, 0, TimeSpan.FromHours(2));
CourseCode pssc = Sample(CourseCode.Create("PSSC"));
CourseCode bd = Sample(CourseCode.Create("BD"));
HashSet<CourseCode> existingCourses = [pssc, bd];
Dictionary<CourseCode, DateTimeOffset> courseEndDates = new()
{
    [pssc] = new DateTimeOffset(2027, 1, 17, 0, 0, 0, TimeSpan.FromHours(2)),
    [bd] = new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.FromHours(2)),
};
ExamHall[] halls = [Hall("A101", 100, ("2027-01-25 09:00", 120)), Hall("C050", 50)];

(string Title, ScheduleExamCommand Command)[] cases =
[
    ("Caz valid: prima dată propusă este liberă",
        new("BD", "2027-01-26 10:00", "2027-01-28 10:00", "2027-01-30 10:00", "90", "80")),
    ("Caz valid: A101 este ocupată la prima dată, se alege a doua",
        new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "90")),
    ("Caz limită: exact 7 zile după curs și exact 50 de studenți în C050",
        new("PSSC", "2027-01-24 08:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "50")),
    ("Caz invalid: toate câmpurile sunt greșite",
        new("pssc", "mâine", "2027-02-30 09:00", "2027-01-29 07:00", "2h", "0")),
    ("Caz invalid: date corecte, dar nicio sală nu este destul de mare",
        new("PSSC", "2027-01-25 09:00", "2027-01-27 09:00", "2027-01-29 12:00", "120", "500")),
];

Console.WriteLine("🎓 Planificarea examenelor din sesiune");
Console.WriteLine("Profesorul propune 3 date, iar sistemul le validează, alocă o sală și publică examenul.");
Console.WriteLine();
Console.WriteLine($"🕒 Acum: {now:yyyy-MM-dd HH:mm}");
Console.WriteLine($"📚 Cursuri: {string.Join(", ", courseEndDates.Select(c => $"{c.Key} (încheiat la {c.Value:yyyy-MM-dd})"))}");
Console.WriteLine($"🏫 Săli: {string.Join(", ", halls.Select(DescribeHall))}");

foreach ((int index, (string title, ScheduleExamCommand command)) in cases.Index())
{
    Console.WriteLine(divider);
    Console.WriteLine($"{index + 1}. {title}");
    Console.WriteLine();
    Console.WriteLine($"   Curs:     {command.CourseCode}");
    Console.WriteLine($"   Date:     {command.ProposedDate1} | {command.ProposedDate2} | {command.ProposedDate3}");
    Console.WriteLine($"   Durată:   {command.Duration}");
    Console.WriteLine($"   Studenți: {command.ExpectedStudents}");
    Console.WriteLine();
    Console.WriteLine(ScheduleExamWorkflow.Publish(command, existingCourses, courseEndDates, halls, now).Match(
        scheduled => $"   ✅ Examen planificat: {scheduled.CourseCode}, {scheduled.StartsAt:yyyy-MM-dd HH:mm}, {scheduled.DurationMinutes} min, sala {scheduled.Room} (capacitate {scheduled.RoomCapacity})",
        error => string.Join(Environment.NewLine, error.ToMessages().Select(message => $"   ❌ {message}"))));
}

Console.WriteLine(divider);

static string DescribeHall(ExamHall hall) =>
    $"{hall.Number} (capacitate {hall.Capacity}{string.Concat(hall.Bookings.Select(b => $", ocupată {b.Start}, {b.Duration}"))})";
