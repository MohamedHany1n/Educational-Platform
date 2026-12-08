# Educational Platform

A web-based educational platform where teachers publish courses, lessons, videos and exams, students enroll and study, parents follow their children's progress, and admins manage the whole system.

Built for the DEPI graduation project (Full Stack .NET track).

## Roles

| Role | What they do |
|------|--------------|
| Admin | Manage teachers, students, courses and reports |
| Teacher | Create courses, lessons, videos and exams, and grade essay questions |
| Student | Enroll in courses, watch lessons, take exams, view grades |
| Parent | Follow children's progress and grades |

## Tech Stack

- Backend: ASP.NET Core MVC
- Database: SQL Server with Entity Framework Core
- Authentication: ASP.NET Core Identity (Cookie Authentication)
- Frontend: Razor Views (HTML5, CSS3, Bootstrap 5)

## Team

| Member | Responsibility |
|--------|----------------|
| Mohamed Hany (Lead) | Setup, identity and login, admin, code review |
| Mohamed Medhat | Teacher features: courses, lessons, videos |
| Omar Ghamry | Exams: questions, attempts, grading |
| Mohamed Hatem | Student, enrollment, parent, notifications |

## Repository Structure

- docs/ : project documentation (planning, requirements, design, testing)
- database/ : database.sql, the full SQL script that creates all tables
- src/ : source code

## Branching Strategy

- main: stable version, used for submission only
- develop: integration branch, all features are merged here
- feature/name: one branch per task, for example feature/teacher-courses

No direct pushes to main or develop. Every change goes through a Pull Request and one review.

## Commit Messages

Use a clear prefix: feat, fix, docs, refactor, test.

Example: feat: add teacher courses page

## Getting Started

Requirements: .NET SDK, SQL Server, Visual Studio or VS Code.

To run the website:

    cd src/EducationalPlatform.Web
    dotnet restore
    dotnet ef database update
    dotnet run

Set your connection string and the first admin account with User Secrets, never in appsettings.json:

    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>"
    dotnet user-secrets set "SeedAdmin:Email" "<admin email>"
    dotnet user-secrets set "SeedAdmin:Password" "<admin password>"

## System Requirements

Software
- Windows, Linux or macOS that can run .NET 10
- .NET 10 SDK (to build from source) or .NET 10 ASP.NET Core Runtime (to run the release)
- SQL Server (the Express edition is enough)
- A modern web browser (the icons load from a CDN, so internet access is needed)

Hardware
- No special hardware. Any computer that can run the software above.

## Download and Run the Packaged Version

Release: https://github.com/MohamedHany1n/Educational-Platform/releases/tag/v1.0.0
(EducationalPlatform-v1.0.zip is the website, database.sql creates the tables.)
The same script is also in this repository: database/database.sql

1. Create an empty SQL Server database and run database.sql on it.
2. Unzip the website and set these environment variables:
   ConnectionStrings__DefaultConnection, SeedAdmin__Email, SeedAdmin__Password
3. Run: dotnet EducationalPlatform.Web.dll
4. Open the address printed in the console and log in with the admin account.

More details: docs/6-final/02-technical-documentation.md

## Documentation

- [Planning](docs/1-planning)
- [Literature Review](docs/2-literature-review)
- [Requirements](docs/3-requirements)
- [Analysis and Design](docs/4-analysis-design)
- [Testing](docs/5-testing)
- [Final Reports](docs/6-final)
- [Project Documentation (PDF)](docs/6-final/Educational-Platform-Project-Documentation.pdf)
- [API Documentation](docs/6-final/03-api-documentation.md)
- [Presentation](docs/6-final/Educational-Platform-Presentation.pptx)
- [Infographic](docs/6-final/Educational-Platform-Infographic.png)
- [Database script](database/database.sql)
