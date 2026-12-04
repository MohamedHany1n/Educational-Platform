# Test Plan

Project: Educational Platform (ASP.NET Core MVC, EF Core, SQL Server)

## 1. Purpose and scope

This plan says what is tested, how, and where the results are kept. It covers the five user areas of the system:
login and registration, student and parent, teacher (courses, lessons, exams), admin, and notifications.

Out of scope: load and performance testing, browser and device compatibility beyond a current desktop browser,
and penetration testing. Security rules that the code enforces (roles, ownership, anti-forgery, private receipts)
are covered by the cases below.

## 2. Test levels

| Level | How | Where |
|-------|-----|-------|
| Automated tests | xUnit, run with `dotnet test`; the database is an in-memory SQLite built from the real model | `src/EducationalPlatform.Tests` |
| Manual test cases | A person follows the steps on the running site and fills the Status column | `docs/5-testing/*-test-cases.md` |
| Bug reports | Problems found and fixed during development, with severity and fix | `docs/5-testing/bug-reports.md` |

## 3. Automated tests

The suite has 130 test methods in 12 files. A method marked as a theory runs once for each data row, so a full
run reports 187 tests (see section 7). Four of them test a real SQL Server database and are skipped unless the
environment variable `EDU_PLATFORM_TEST_SQLSERVER` holds a connection string; the other 183 run on in-memory SQLite.
The "Tests" column below counts test methods.

| File | Tests | What it checks |
|------|-------|----------------|
| `AdminRepositoryTests` | 8 | Payment approval creates the enrollment; a request cannot be approved twice; one approved payment per enrollment; too long a rejection reason; duplicate phone numbers refused, empty phones allowed |
| `AdminCoursesAndReportsTests` | 8 | Admin course list; hide and show a course (hidden course leaves the student catalog); delete only a course with no enrollments; payment status counts; report revenue counts approved payments only |
| `PaymentConcurrencyTests` | 3 | Two admins acting on the same request at the same time: exactly one wins |
| `SqlServerPaymentConcurrencyTests` | 4 | The same concurrency rules on a real SQL Server (skipped without the connection string) |
| `StudentCourseRepositoryTests` | 17 | Catalog shows published courses only; one pending request per student and course; retry after a rejection; duplicate transaction number; free enrollment; database-level rules; simultaneous requests |
| `StudentCourseServiceTests` | 19 | Subscribe rules: price taken from the database, transaction number cleaned, sender phone, free course refused, already enrolled, pending request, receipt storage failures |
| `StudentLearningRepositoryTests` | 16 | My courses and progress percent; lesson access only for enrolled students; first unfinished lesson; marking lessons done and undone without touching other students |
| `ParentRepositoryTests` | 7 | A parent sees only linked, non-deleted children; report with courses, progress and graded exam results; no data of other students |
| `NotificationTests` | 8 | Create, newest first, mark one or all as read for the owner only; payment approve and reject send the right message; a failed approval sends none |
| `ReceiptStorageTests` | 11 | Receipt images are stored privately; file name and type checks; nothing outside the receipts folder can be read or deleted |
| `VideoUrlHelperTests` | 3 | YouTube links become a safe embed; any other link is not embedded; only http and https links are accepted |
| `ControllerTests` | 26 | Every controller is locked to its role; every POST action checks the anti-forgery token; student subscribe, free enrollment, my payments, lesson page and progress; parent pages hide other parents' children; admin receipt is served privately |

Not covered by automated tests: the exam controllers (create, questions, taking, grading, leaderboard), login and
registration, and the teacher course and lesson pages. These are covered by the manual cases.

## 4. Manual test cases

| File | Area | Cases |
|------|------|-------|
| `login-register-test-cases.md` | Login, registration, lockout, password change | 44 |
| `student-parent-test-cases.md` | Catalog, subscribe, learning, parent follow-up | 65 |
| `teacher-courses-lessons-test-cases.md` | Courses, publish, lessons | 27 |
| `exams-test-cases.md` | Exams for teacher and student, grading, leaderboard | 68 |
| `admin-test-cases.md` | Dashboard, accounts, payments, courses, reports | 63 |
| `notifications-test-cases.md` | Bell, counter, payment and exam notifications | 27 |
| **Total** | | **294** |

Status values used in the tables: Pass, Fail (with the bug number), Blocked.

## 5. Test environment

- Windows with Visual Studio 2026 or the .NET SDK for .NET 10, and SQL Server (LocalDB or full) for manual runs.
- Database created from the project's migrations.
- Test users: one admin, one teacher, two students, one parent linked to a student (created from the admin pages).
- A current desktop browser. Some cases use the browser developer tools to send a request
  the page does not offer; they check that the server refuses it.

## 6. Entry and exit criteria

Entry: the code builds, the migrations are applied, and the test users exist.

Exit: all automated tests pass; every manual case is Pass or has a bug report; no open bug of High severity.
Bugs found are written in `bug-reports.md` with steps, severity, fix and verification.

## 7. Results

Run on 4 December 2026 with `dotnet test` (.NET 10.0.15, xUnit 2.9.3):

| Item | Result |
|------|--------|
| Automated tests (total) | 187 |
| Passed | 183 |
| Failed | 0 |
| Skipped | 4 (the SQL Server provider tests, no connection string set) |
| Manual cases: Pass / Fail / Blocked | To be filled by the team |
| Open bugs | To be filled by the team |
