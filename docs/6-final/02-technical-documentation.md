# Technical Documentation

Educational Platform: a web application where teachers publish courses, lessons and exams, students pay for and
study courses, parents follow their children, and an admin manages everything.

This document describes the system as it is built in the `develop` branch. For the original design diagrams see
`docs/4-analysis-design`; where the two differ, this document is the current one (section 4.3 lists the differences).

## 1. Technology

| Part | Technology |
|------|------------|
| Web framework | ASP.NET Core MVC on .NET 10 (server-side Razor views) |
| Data access | Entity Framework Core 10, code-first migrations |
| Database | SQL Server |
| Accounts and roles | ASP.NET Core Identity with cookie authentication (`ApplicationUser`, integer keys) |
| Front end | Razor views, Bootstrap 5, jQuery validation, Bootstrap Icons (loaded from a CDN) |
| Files | Payment receipt images in a private folder on the server; course videos are external links |
| Tests | xUnit with an in-memory SQLite database (`src/EducationalPlatform.Tests`) |

## 2. Solution layout

```
EducationalPlatform.slnx
src/
  EducationalPlatform.Web/        the website
    Controllers/                  one controller per area (section 4)
    Services/                     business rules (payments, notifications, receipts, learning)
    Repositories/                 database queries for those services
    Models/                       entities, enums, view models
    Data/                         ApplicationDbContext, DbSeeder
    Migrations/                   EF Core migrations
    ViewComponents/               the notification bell
    Views/                        Razor pages, one folder per controller
    wwwroot/                      css, js, libraries
    PrivateStorage/               payment receipts (created at run time, not in Git)
  EducationalPlatform.Tests/      automated tests
docs/                             project documentation
```

## 3. Roles

Four roles are created at start-up: **Admin**, **Teacher**, **Student**, **Parent**.

| Role | How the account is created | Main area |
|------|----------------------------|-----------|
| Admin | The first admin comes from configuration (section 8); the seeder creates it if it does not exist | `/Admin` |
| Teacher | Created by the admin | `/TeacherCourses`, `/TeacherLessons`, `/Exams` |
| Student | Registers on the site; the account stays inactive until the admin approves it | `/StudentCourses`, `/StudentLearning`, `/StudentExams` |
| Parent | Created and linked to students by the admin | `/Parent` |

Every page needs a logged-in user unless the controller or action is marked `[AllowAnonymous]` (a fallback
authorization policy in `Program.cs`). Only `AccountController` and `HomeController` are anonymous.

## 4. Architecture

### 4.1 Layers

```mermaid
flowchart TB
    B[Browser] -->|HTTPS, auth cookie| C[Controllers]
    C --> S[Services: business rules]
    S --> R[Repositories: EF Core queries]
    R --> DB[(SQL Server)]
    S --> FS[(PrivateStorage: receipts)]
    C -. exams only .-> DB
```

Controllers receive the request, check the model and the role, and return a view or a redirect. Services hold the
rules. Repositories run the queries. All of them are registered as scoped services in `Program.cs`.

### 4.2 Controllers

| Controller | Role | What it does |
|------------|------|--------------|
| `AccountController` | Anonymous | Login, logout, student registration, access denied |
| `HomeController` | Anonymous | Landing page, teacher page |
| `ProfileController` | Any logged-in user | Change password |
| `NotificationsController` | Any logged-in user | List, open and mark notifications as read |
| `AdminController` | Admin | Dashboard, pending accounts, teachers, students, parents, courses, payment review, reports |
| `TeacherCoursesController` | Teacher | Create, edit, publish and delete own courses |
| `TeacherLessonsController` | Teacher | Lessons of own courses, video link, order |
| `ExamsController` | Teacher | Exams, questions, publish, essay grading, leaderboard |
| `StudentCoursesController` | Student | Catalog, course details, subscribe with a receipt, free enrollment, my payments |
| `StudentLearningController` | Student | My courses, lesson page, mark a lesson as done |
| `StudentExamsController` | Student | Available exams, start, take, save answer, submit, history |
| `ParentController` | Parent | Children list and a read-only report for each child |

Routing is the default `{controller=Home}/{action=Index}/{id?}`.

### 4.3 Where the code differs from the design documents

- The design documents show Controllers, then Services, then Repositories for every module. The admin, teacher
  courses and lessons, student courses and learning, parent and notification modules follow that. `ExamsController`
  and `StudentExamsController` use `ApplicationDbContext` directly and keep the exam rules inside the controller.
- Notifications are an extra module with its own table, service and bell (not in the first design).
- Courses can be hidden by the admin (`IsHiddenByAdmin`), and free courses can be joined without a payment.
- Course thumbnails exist in the model (`ThumbnailPath`); receipts are stored privately, not under `wwwroot`.

## 5. Database

### 5.1 Entity relationships

```mermaid
erDiagram
    ApplicationUser ||--o{ Course : teaches
    ApplicationUser ||--o{ PaymentRequest : submits
    ApplicationUser ||--o{ Enrollment : has
    ApplicationUser ||--o{ ExamAttempt : takes
    ApplicationUser ||--o{ Notification : receives
    ApplicationUser ||--o{ ParentStudent : "parent of / child of"
    ApplicationUser ||--o{ LessonProgress : completes
    Course ||--o{ Lesson : contains
    Course ||--o{ Exam : has
    Course ||--o{ PaymentRequest : "paid for"
    Course ||--o{ Enrollment : "joined by"
    PaymentRequest ||--o| Enrollment : creates
    Lesson ||--o{ LessonProgress : tracked
    Exam ||--o{ Question : contains
    Exam ||--o{ ExamAttempt : "attempted as"
    Question ||--o{ QuestionOption : offers
    ExamAttempt ||--o{ AttemptAnswer : holds
    Question ||--o{ AttemptAnswer : answered
    AttemptAnswer ||--o{ AttemptAnswerOption : selects
    QuestionOption ||--o{ AttemptAnswerOption : chosen
```

### 5.2 Rules the database enforces

| Rule | How |
|------|-----|
| A phone number belongs to one account; empty phones do not conflict | Unique filtered index on `PhoneNumber` where not null |
| One enrollment per student and course | Unique index on `(StudentId, CourseId)` |
| One pending payment request per student and course; a rejected student can try again | Unique filtered index on `(StudentId, CourseId)` where `Status = 'Pending'` |
| The same transaction number cannot be used twice for one payment method | Unique index on `(PaymentMethod, TransactionNumber)` |
| A free-course enrollment has no payment request | `Enrollment.PaymentRequestId` is optional |
| One answer per question in an attempt; one row per selected option | Unique indexes on `(AttemptId, QuestionId)` and `(AttemptAnswerId, QuestionOptionId)` |
| Attempt numbers are unique per student and exam | Unique index on `(ExamId, StudentId, AttemptNumber)` |
| Exam and question values make sense | Check constraints: duration > 0, max attempts > 0, marks > 0, type is MCQ or Essay, attempt number >= 1 |
| Cascade delete only along the owner chain | Only Lesson to Course, Question to Exam, Option to Question, Answer to Attempt, Selected option to Answer cascade; everything else is restricted |

Enums (`PaymentMethod`: InstaPay, VodafoneCash; `PaymentStatus`: Pending, Approved, Rejected; `QuestionType`: MCQ,
Essay; `AttemptStatus`: InProgress, Submitted, Graded) are stored as text.

Accounts are never removed from the table: a student the admin deletes is flagged `IsDeleted`, so payments,
progress and grades are kept.

## 6. Main workflows

### 6.1 Registration and approval

A student registers (name, email, password, own phone, parent phone). The account is created with `IsActive = false`
and the role Student. Login with the right password but an inactive or deleted account is refused with the message
that the account is waiting for approval or was stopped. The admin approves from "Pending accounts"; approve and
reject work only on accounts that are really pending.

Login checks the password first (and counts failed attempts, with lockout enabled), then the account status. The
ASP.NET Core Identity default lockout settings are used. A wrong email and a wrong password give the same message.

### 6.2 Paying for a course

```mermaid
sequenceDiagram
    actor S as Student
    participant W as Web app
    participant D as SQL Server
    actor A as Admin
    S->>W: Subscribe (method, transaction no., sender phone, receipt image)
    W->>W: Check rules and receipt image
    W->>D: Save PaymentRequest (Pending)
    A->>W: Open the request and the private receipt
    A->>W: Approve
    W->>D: One transaction: Pending to Approved, create Enrollment
    W->>D: Notification for the student
    S->>W: Opens My courses and watches lessons
```

Rules checked when the student submits: the course is published and paid, the student is not enrolled, there is no
pending request for the course, the transaction number is new for that method, the sender phone is valid, and the
receipt is a real JPG, PNG or WEBP of at most 5 MB (the first bytes are checked, not only the extension). The price
saved is the one in the database, not the one posted by the form. Free courses are joined directly with no request.

Approval and rejection compete on the same condition (`Status = Pending`), so two admins cannot act on the same
request. Approval and the enrollment it creates are saved in one transaction; if the student is already enrolled the
approval is rolled back. A notification is sent after the review, and a failure to save it never undoes the review.

### 6.3 Exams

1. The teacher creates an exam for an own course (1 to 300 minutes, 1 to 20 attempts), adds MCQ and essay questions
   with marks, and publishes it. An exam without questions cannot be published.
2. Once any student has started the exam, questions can no longer be added, edited or deleted, and the exam cannot
   be deleted.
3. An enrolled student sees published exams of the enrolled courses and starts an attempt. A per-student, per-exam
   lock stops a double click from creating two attempts. An unfinished attempt is continued, not duplicated.
4. Answers are saved while the student works. Submit, save and the expiry check run inside a transaction that takes
   a SQL Server application lock per attempt, so they cannot overwrite each other.
5. Grading (one place in the code, used for manual submit and for time-out): an MCQ gets full marks only when the
   chosen options equal all the correct options; an essay with text waits for the teacher; an empty essay gets 0.
   With no waiting essay the attempt is `Graded` at once; otherwise it is `Submitted`.
6. When time is up the attempt is submitted automatically with the saved answers. A manual submit with an
   unanswered question is refused. The server allows 5 seconds after expiry for the last save and 3 seconds early
   for the submit button.
7. The teacher grades the essays from "Pending grading" (score between 0 and the question marks, feedback up to 500
   characters). The total is the sum of all scores, the attempt becomes `Graded`, and the student and the linked
   parents get a notification, all in one save.
8. The leaderboard shows each student's best graded score with competition ranking (1, 1, 3).

### 6.4 Notifications

A notification is a short message (up to 500 characters) with an optional link inside the site. They are created
when a payment request is approved or rejected, and when a teacher finishes grading an attempt (for the student and
for each linked parent). An exam with only MCQ questions is graded on submit and sends none. The bell in the top menu shows the unread
count. Opening and "mark all as read" are POST requests; every query filters by the logged-in user, so nobody can
read or change another user's notification. Only links that start with `/` are followed.

### 6.5 Parent follow-up

The admin links a parent to students. The parent sees only linked, non-deleted children, with course progress and
graded exam results (attempts that wait for essay grading are hidden). Another parent's child gives the same
"not found" as a child that does not exist.

## 7. Security

| Area | What is done |
|------|--------------|
| Access | Role attributes on every controller; fallback policy requires login; ownership checks in queries (a teacher reaches only own courses and exams, a student only own attempts) |
| Forms | Every POST action validates the anti-forgery token (checked by an automated test) |
| Passwords | Identity hashing; at least 6 characters with a digit; lockout on repeated failures |
| Receipts | Stored outside `wwwroot` in `PrivateStorage/payments` under a random name; served only to the admin through an action that sets no-cache and no-sniff headers; names are matched against a strict pattern and the resolved path must stay inside the folder |
| Uploads | Size limit, extension and file-header check |
| Redirects | Login and notification redirects accept local URLs only |
| Videos | Only http and https links; YouTube links become a no-cookie embed built from the video ID; any other link is shown as a link |
| Secrets | Connection string and first admin are read from configuration; the repository holds no admin password |
| Concurrency | Unique and filtered indexes, conditional updates and transactions (payments, enrollment, phones), application locks (exam attempts) |

## 8. Configuration

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection. `appsettings.json` holds a local development default (`.\SQLEXPRESS`, Windows login) |
| `SeedAdmin:Email`, `SeedAdmin:Password` | The first admin account. If either is empty, no admin is created and a warning is logged |
| `SeedAdmin:FullName` | Optional display name (default "Administrator") |

During development use User Secrets (never `appsettings.json`):

```
cd src/EducationalPlatform.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>"
dotnet user-secrets set "SeedAdmin:Email" "<admin email>"
dotnet user-secrets set "SeedAdmin:Password" "<admin password>"
```

On a server use environment variables with the same names, written with a double underscore
(`ConnectionStrings__DefaultConnection`, `SeedAdmin__Email`, `SeedAdmin__Password`).

## 9. Build, run and test

Requirements: .NET 10 SDK, SQL Server (Express or LocalDB is enough), the `dotnet-ef` tool.

```
cd src/EducationalPlatform.Web
dotnet restore
dotnet ef database update      # the app does not migrate by itself
dotnet run

cd ../..
dotnet test                    # automated tests
```

The seeder runs at every start: it creates the four roles and, when configured, the first admin.

## 10. Deployment

1. Publish: `dotnet publish src/EducationalPlatform.Web -c Release -o publish`.
2. Create the database. Either run `dotnet ef database update` against it, or generate a script with
   `dotnet ef migrations script --idempotent` and run that on the server.
3. Set the environment variables of section 8 on the host.
4. Run the published app behind IIS or Nginx (Kestrel), over HTTPS. The app redirects to HTTPS and, outside
   Development, uses the `/Home/Error` page and HSTS.
5. Keep `PrivateStorage/` on persistent disk and back it up. If it is lost, the payment records stay in the
   database but the receipt images are gone. A host with a disk that is wiped on every deploy needs the receipts folder moved to a persistent volume.

## 11. Known limits

- No payment gateway: payment is reviewed by hand by the admin (by design).
- No email sending: nothing is sent when an account is approved or a password is forgotten; there is no
  password-reset page, an admin must help.
- Notifications are in-app only and are created for payment review and exam grading.
- The exam controllers have no automated tests; they are covered by manual cases (`docs/5-testing/exams-test-cases.md`).
- The bell and some icons need internet access (Bootstrap Icons from a CDN).
