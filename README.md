# PSSC – Exam Session Scheduling

A functional Domain-Driven Design (DDD) implementation of an **exam scheduling workflow**, built for the PSSC labs in **.NET 10 / C# 14**.

A professor proposes a course exam with three candidate dates (in order of preference). The system validates the proposal, allocates the smallest suitable exam hall on the earliest workable date, and publishes the exam as an `ExamScheduledEvent`. Expected failures are returned as `Result` values, not thrown as exceptions.

## Workflow

```
ScheduleExamCommand (raw strings)
        │
        ▼
ExamScheduling.Unvalidated
        │  Validate(existingCourses, courseEndDates, now)   → all validation errors at once
        ▼
ExamScheduling.Validated
        │  AllocateRoom(halls)                              → NoHallLargeEnough | NoHallFree
        ▼
ExamScheduling.RoomAllocated
        │  Publish(now)                                     → total, cannot fail
        ▼
ExamScheduling.Published ──ToEvent()──► ExamScheduledEvent
```

The pure core is `ScheduleExamWorkflow.Publish(command, existingCourses, courseEndDates, halls, now)`, which returns `Result<ExamScheduledEvent, ScheduleExamError>`. All dependencies, including the clock, are passed in as parameters, so the function is deterministic and easy to test.

## Business rules

**Input values (value objects)**

| Value object | Rule | Valid | Invalid |
|---|---|---|---|
| `CourseCode` | 2–4 uppercase letters, optionally followed by one digit | `PSSC`, `BD`, `MATH1` | `pssc`, `P`, `ABCDE` |
| `ExamDate` | Format `yyyy-MM-dd HH:mm`, a real calendar date, start time between 08:00 and 20:00 inclusive | `2027-01-25 09:00` | `25.01.2027`, `2027-02-30 09:00`, `2027-01-25 07:59` |
| `Duration` | Whole minutes between 30 and 240 | `30`, `120`, `240` | `29`, `241`, `2h` |
| `Capacity` | Whole number, at least 1 | `1`, `120` | `0`, `-5`, `12.5` |
| `RoomNumber` | One uppercase letter followed by 3 digits | `A101`, `B012` | `a101`, `A1`, `101` |

**Validation** (every error is reported, not just the first)

- The course must exist in the catalog and have a known end date.
- Each proposed date must fall at least **7 days** after the course ends.
- Each proposed date must be in the future relative to `now`.
- The same date cannot be proposed more than once.

**Room allocation**

- A hall is suitable if it has at least as many seats as expected students and is free for the full duration of the exam. Back-to-back bookings are allowed.
- Proposed dates are tried in order of preference; on the first date that works, the **smallest** suitable hall is chosen, keeping larger halls free for larger exams.
- Ties between halls of the same size are broken by room number, so the result does not depend on input order.
- If no hall is large enough, the error is `NoHallLargeEnough`, which the administrator fixes. If halls are large enough but booked on every proposed date, the error is `NoHallFree`, which the professor fixes by proposing other dates.

## Project structure

```
ExamSession.slnx
Directory.Build.props              # net10.0, nullable, implicit usings, warnings as errors
.github/copilot-instructions.md    # coding conventions for the functional DDD style
src/
├── ExamSession.Domain/
│   ├── Commands/       ScheduleExamCommand
│   ├── Common/         Result<T, TError>, Result.Combine (error accumulation)
│   ├── Errors/         ValidationError, AllocateRoomError, ScheduleExamError
│   ├── Events/         ExamScheduledEvent + ToEvent()
│   ├── Operations/     ExamSchedulingValidation, ExamSchedulingRoomAllocation, ExamSchedulingPublishing
│   ├── States/         ExamScheduling (closed state type), ExamHall
│   ├── ValueObjects/   CourseCode, ExamDate, Duration, Capacity, RoomNumber (+ their error types)
│   └── Workflows/      ScheduleExamWorkflow
└── ExamSession.App/    Console demo
    ├── Program.cs      Runs the workflow on 5 sample commands
    ├── ManualChecks.cs Detailed checks of each value object, state and operation
    └── SampleData.cs   Helpers for building sample data
```

## Design principles

The full set of conventions is in [`.github/copilot-instructions.md`](.github/copilot-instructions.md). In short:

- **Value objects** are `sealed record`s with a private constructor and `Create`/`Parse` smart constructors that return `Result<T, TError>` instead of throwing.
- **Entity states** form a closed choice type (`ExamScheduling.Unvalidated | Validated | RoomAllocated | Published`) with an exhaustive `Match`. There is no "invalid" state.
- **Operations** are pure functions written as C# 14 `extension` members on the exact state they transform, so calling one on the wrong state does not compile.
- **Errors** are closed `abstract record` hierarchies that render themselves with `ToMessage()`/`ToMessages()`.
- **Events** are success-only. A failure is a `Result.Error`, not an event.
- No `DateTime.Now` in the domain: the clock is always a parameter.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download). The code uses C# 14 features (`extension` blocks, the `field` keyword), so older SDKs will not compile it.

### Build

```bash
dotnet build ExamSession.slnx
```

### Run the demo

```bash
dotnet run --project src/ExamSession.App
```

This runs the workflow on five sample commands against a fixed clock (2027-01-18 12:00), so the output is the same on every run:

1. Valid: the first proposed date is free
2. Valid: A101 is booked on the first date, so the second date is chosen
3. Edge case: exactly 7 days after the course ends and exactly 50 students in a 50-seat hall
4. Invalid: every field is wrong, and all errors are listed
5. Invalid: the data is correct, but no hall is large enough

### Run the detailed checks

```bash
dotnet run --project src/ExamSession.App -- checks
```

This exercises each value object with valid and invalid inputs, prints every `ExamScheduling` state, and runs boundary cases for validation and room allocation.

> **Note:** the console output and error messages are in Romanian.

## Example usage

```csharp
ScheduleExamCommand command = new(
    CourseCode: "PSSC",
    ProposedDate1: "2027-01-25 09:00",
    ProposedDate2: "2027-01-27 09:00",
    ProposedDate3: "2027-01-29 12:00",
    Duration: "120",
    ExpectedStudents: "90");

string output = ScheduleExamWorkflow.Publish(command, existingCourses, courseEndDates, halls, now).Match(
    scheduled => $"Scheduled {scheduled.CourseCode} at {scheduled.StartsAt:yyyy-MM-dd HH:mm} in {scheduled.Room}",
    error => string.Join(Environment.NewLine, error.ToMessages()));
```
